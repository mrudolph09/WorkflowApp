using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Workflow.Models;

namespace Workflow.Services;

/// <inheritdoc cref="ITaskStateStore" />
public sealed class TaskStateStore : ITaskStateStore
{
    // Enums as strings and camelCase property names, so the file on disk is exactly the shape
    // SPEC section 5.2 documents and a future reordering of WorkflowPhase cannot silently
    // reinterpret an old journal.
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    // No JsonStringEnumConverter on the READ path: see the remark on TryLoad.
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <inheritdoc />
    public TaskState? TryLoad(TaskPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        try
        {
            if (!File.Exists(paths.StateAbsolute))
            {
                return null;
            }

            // Deliberately NOT Deserialize<TaskState>. JsonStringEnumConverter throws
            // JsonException on a string it cannot map to an enum member, so ONE hand-edited
            // "phase": "Nonsense" would make this method return null and hide the whole task -
            // and the normaliser below would never run. The DTO keeps phase and status as
            // strings so an unmappable entry can be dropped on its own (SPEC 5.2, R3, D19).
            var dto = JsonSerializer.Deserialize<TaskStateDto>(
                File.ReadAllText(paths.StateAbsolute), ReadOptions);

            if (dto is null || dto.Version > TaskState.CurrentVersion)
            {
                return null;
            }

            // Parsed before the phases: the mode decides which pipeline they are normalised to.
            var mode = ParseMode(dto.ReviewMode);

            return new TaskState
            {
                // A journal written before the version field existed reads as 0; treat it as this
                // build's schema rather than as a downgrade.
                Version = dto.Version > 0 ? dto.Version : TaskState.CurrentVersion,
                TaskDescription = dto.TaskDescription ?? string.Empty,
                CreatedUtc = dto.CreatedUtc,
                UpdatedUtc = dto.UpdatedUtc,
                Dismissed = dto.Dismissed,

                // Absent in every journal written before these fields existed. System.Text.Json
                // leaves a missing property at the DTO's default, which is exactly the documented
                // false/null/false, so an old record loads as a normal task (requirement 1.7).
                SubtasksEnabled = dto.SubtasksEnabled,
                WorkflowDirectory = dto.WorkflowDirectory,
                ImplementationCompletedManually = dto.ImplementationCompletedManually,
                ReviewMode = mode,
                Phases = Normalise(dto.Phases?.Select(ToPhaseState), mode),
            };
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public bool TryCreate(TaskPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // Not Save: Save recreates the folder and publishes with overwrite: true through the fixed
        // "<journal>.tmp", which another creator or Save itself may share. A per-call name keeps
        // every publisher on its own file (Workflow_LoadFix spec 5.3, D3).
        var temporary = $"{paths.StateAbsolute}.{Guid.NewGuid():N}.tmp";
        var state = CreateEmpty();
        state.UpdatedUtc = state.CreatedUtc;

        try
        {
            // No Directory.Exists/File.Exists probe and no CreateDirectory: a vanished folder makes
            // this write throw DirectoryNotFoundException, and the move's atomic refusal of an
            // occupied target IS the existence check - there is no check-then-act window.
            File.WriteAllText(temporary, JsonSerializer.Serialize(state, WriteOptions));
            File.Move(temporary, paths.StateAbsolute, overwrite: false);
            return true;
        }
        catch (IOException)
        {
            // Already exists, folder missing, or the write failed: never overwritten, never thrown.
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            // A no-op after a successful move; otherwise no *.tmp may survive.
            TryDelete(temporary);
        }
    }

    /// <inheritdoc />
    public void SaveDescription(TaskPaths paths, string taskDescription)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var state = TryLoad(paths) ?? CreateEmpty();
        state.TaskDescription = taskDescription ?? string.Empty;
        state.Dismissed = false;
        Save(paths, state);
    }

    /// <inheritdoc />
    public void RecordPhase(TaskPaths paths, WorkflowPhase phase, PhaseStatus status)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var state = TryLoad(paths) ?? CreateEmpty();
        var index = IndexOf(state, phase);

        if (index < 0)
        {
            // Not a phase of this journal's pipeline: nothing to record.
            return;
        }

        // A skip is stamped like a completion: its time is the baseline the next phase's evidence is
        // compared against (PhaseReconciliation.Promote, Workflow_LoadFix spec 7.2).
        state.Phases[index] = new TaskPhaseState(
            phase,
            status,
            status is PhaseStatus.Completed or PhaseStatus.Skipped ? DateTimeOffset.UtcNow : null);

        Save(paths, state);
    }

    /// <inheritdoc />
    public TaskState? TrySkipPhases(TaskPaths paths, IReadOnlyCollection<WorkflowPhase> phases)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(phases);

        var state = TryLoad(paths);
        if (state is null)
        {
            // No journal or an unreadable one: never invented, never overwritten.
            return null;
        }

        // One stamp for every skip: the shared time is the baseline the next phase's evidence is
        // compared against (PhaseReconciliation.Promote, Workflow_LoadFix spec 7.2).
        var now = DateTimeOffset.UtcNow;
        var changed = false;

        foreach (var phase in phases)
        {
            var index = IndexOf(state, phase);

            // Judged by the status just read, never by an earlier snapshot: a Review another writer
            // recorded Completed before this read stays Completed (spec 8.4, F24).
            if (index < 0 || IsDone(state, phase))
            {
                continue;
            }

            state.Phases[index] = new TaskPhaseState(phase, PhaseStatus.Skipped, now);
            changed = true;
        }

        if (changed)
        {
            Save(paths, state);
        }

        // Save swallows a failed write, so the read-back is the only proof that the skip landed.
        var readBack = TryLoad(paths);
        return readBack is not null && phases.All(phase => IsDone(readBack, phase)) ? readBack : null;
    }

    /// <inheritdoc />
    public void ReplacePhases(TaskPaths paths, IReadOnlyList<TaskPhaseState> phases)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(phases);

        var state = TryLoad(paths);
        if (state is null)
        {
            // Nothing on disk to correct. Creating a journal here would invent a task that the
            // scan has never seen.
            return;
        }

        state.Phases = Normalise(phases, state.ReviewMode);
        Save(paths, state, stampUpdated: false);
    }

    /// <inheritdoc />
    public void SetDismissed(TaskPaths paths, bool dismissed)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var state = TryLoad(paths);
        if (state is null)
        {
            return;
        }

        state.Dismissed = dismissed;
        Save(paths, state);
    }

    /// <inheritdoc />
    public void SaveSubtaskSettings(TaskPaths paths, bool enabled, string? workflowDirectory)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // Read-modify-write over the whole record: every other field, Dismissed included, is
        // carried across untouched because it was just loaded from the file being rewritten.
        var state = TryLoad(paths) ?? CreateEmpty();
        state.SubtasksEnabled = enabled;
        state.WorkflowDirectory = workflowDirectory;
        Save(paths, state);
    }

    /// <inheritdoc />
    public void SaveReviewMode(TaskPaths paths, ReviewMode mode)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // Read-modify-write like SaveSubtaskSettings: every other field is carried across untouched,
        // and the phases shared by both pipelines keep their status and stamp.
        var state = TryLoad(paths) ?? CreateEmpty();
        state.ReviewMode = mode;
        state.Phases = Normalise(state.Phases, mode);
        Save(paths, state);
    }

    /// <inheritdoc />
    public void SetImplementationCompletedManually(TaskPaths paths, bool completedManually)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var state = TryLoad(paths);
        if (state is null)
        {
            // Mirrors SetDismissed: there is no run to override.
            return;
        }

        state.ImplementationCompletedManually = completedManually;
        Save(paths, state);
    }

    // A phase outside the journal's pipeline is never done, so it fails the proof instead of throwing.
    private static bool IsDone(TaskState state, WorkflowPhase phase)
    {
        var index = IndexOf(state, phase);
        return index >= 0 && PhaseReconciliation.IsDone(state.Phases[index].Status);
    }

    // The journal holds only its mode's pipeline, so an entry's position says nothing about its
    // phase: entries are found by phase. -1 when the phase is not in this journal.
    private static int IndexOf(TaskState state, WorkflowPhase phase)
    {
        for (var i = 0; i < state.Phases.Count; i++)
        {
            if (state.Phases[i].Phase == phase)
            {
                return i;
            }
        }

        return -1;
    }

    // Only the exact names are accepted (WF_CHALLENGE D13). Not the generic enum parser: it accepts
    // numeric strings and composites such as "Review, Challenge", which parses to the defined value
    // Challenge. Absent, empty or anything else reads as Review - the mode of every older journal.
    private static ReviewMode ParseMode(string? value) =>
        string.Equals(value, nameof(ReviewMode.Challenge), StringComparison.OrdinalIgnoreCase)
            ? ReviewMode.Challenge
            : ReviewMode.Review;

    private static TaskState CreateEmpty() => new()
    {
        CreatedUtc = DateTimeOffset.UtcNow,
        Phases = Normalise([], ReviewMode.Review),
    };

    // One journal entry, as it appears on disk. Enum.TryParse also accepts a NUMERIC string, so
    // every parse is followed by Enum.IsDefined - otherwise "phase": "7" would sail through as an
    // undefined (WorkflowPhase)7 that no pipeline and no catalogue lookup knows.
    private static TaskPhaseState? ToPhaseState(TaskPhaseStateDto? entry)
    {
        if (entry is null
            || !Enum.TryParse<WorkflowPhase>(entry.Phase, ignoreCase: true, out var phase)
            || !Enum.IsDefined(phase)
            || !Enum.TryParse<PhaseStatus>(entry.Status, ignoreCase: true, out var status)
            || !Enum.IsDefined(status))
        {
            // Unknown or misspelled name: drop this entry and keep the rest of the journal.
            return null;
        }

        return new TaskPhaseState(phase, status, entry.CompletedUtc);
    }

    // A journal may be hand-edited, truncated, or written by an older build. Everything downstream
    // walks Phases in pipeline order, so the array is rebuilt to exactly the phases of the mode's
    // pipeline, in that order, before anyone sees it: an existing entry is kept, a missing one
    // starts Pending, and an entry of a phase outside that pipeline (the other mode's) is dropped.
    private static Collection<TaskPhaseState> Normalise(IEnumerable<TaskPhaseState?>? existing, ReviewMode mode)
    {
        var byPhase = new Dictionary<WorkflowPhase, TaskPhaseState>();

        foreach (var entry in existing ?? [])
        {
            if (entry is not null)
            {
                byPhase[entry.Phase] = entry;
            }
        }

        var result = new Collection<TaskPhaseState>();

        foreach (var phase in PhasePipeline.For(mode))
        {
            result.Add(byPhase.TryGetValue(phase, out var found)
                ? found
                : new TaskPhaseState(phase, PhaseStatus.Pending, null));
        }

        return result;
    }

    // Mirrors SettingsService.Save: a journal write that fails must never take down a live
    // workflow run. Only recovery is degraded.
    private static void Save(TaskPaths paths, TaskState state, bool stampUpdated = true)
    {
        if (stampUpdated || state.UpdatedUtc == default)
        {
            state.UpdatedUtc = DateTimeOffset.UtcNow;
        }

        if (state.CreatedUtc == default)
        {
            state.CreatedUtc = state.UpdatedUtc;
        }

        var temporary = paths.StateAbsolute + ".tmp";

        try
        {
            Directory.CreateDirectory(paths.TaskDirectory);
            File.WriteAllText(temporary, JsonSerializer.Serialize(state, WriteOptions));
            File.Move(temporary, paths.StateAbsolute, overwrite: true);
        }
        catch (IOException)
        {
            // See the remark above.
        }
        catch (UnauthorizedAccessException)
        {
            // See the remark above.
        }
        finally
        {
            TryDelete(temporary);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Nothing further can be done.
        }
        catch (UnauthorizedAccessException)
        {
            // Nothing further can be done.
        }
    }

    // The READ shape. Deliberately not TaskState: every field is as permissive as the file can
    // be, so a single bad entry costs itself and nothing else (SPEC 5.2).
    private sealed class TaskStateDto
    {
        public int Version { get; set; }

        public string? TaskDescription { get; set; }

        public DateTimeOffset CreatedUtc { get; set; }

        public DateTimeOffset UpdatedUtc { get; set; }

        public bool Dismissed { get; set; }

        public bool SubtasksEnabled { get; set; }

        public string? WorkflowDirectory { get; set; }

        public bool ImplementationCompletedManually { get; set; }

        // A string, not the enum: parsed by exact name in ParseMode (WF_CHALLENGE D13).
        public string? ReviewMode { get; set; }

        public List<TaskPhaseStateDto?>? Phases { get; set; }
    }

    private sealed class TaskPhaseStateDto
    {
        public string? Phase { get; set; }

        public string? Status { get; set; }

        public DateTimeOffset? CompletedUtc { get; set; }
    }
}
