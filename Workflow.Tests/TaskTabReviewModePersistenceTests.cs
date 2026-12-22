using System.IO;
using System.Windows.Threading;
using Workflow.Models;
using Workflow.Services;
using Workflow.Terminal;
using Workflow.Tests.Fakes;
using Workflow.ViewModels;

namespace Workflow.Tests;

/// <remarks>
/// WF_CHALLENGE spec 7.3 (persistence part) and D12: the tab writes a toggle to the journal at once and
/// verifies it by reload, reverts the switch when the write did not land, adopts the journal's mode
/// (the journal wins), saves the mode when a run starts, hands the run a delegate over the switch and
/// re-derives a start phase that lies outside the pipeline of the tab's mode.
/// </remarks>
public sealed class TaskTabReviewModePersistenceTests : IDisposable
{
    private const string TaskName = "alpha";

    private const string RevertMessage =
        "Der Prüfmodus konnte nicht gespeichert werden; der Task bleibt im bisherigen Modus.";

    private static readonly DateTimeOffset Stamp = new(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);

    private readonly string _root;
    private readonly SettingsService _settings;
    private readonly FakeTaskStateStore _store = new();

    public TaskTabReviewModePersistenceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "wf-modepersist-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _settings = new SettingsService(Path.Combine(_root, "settings.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private TaskPaths Paths => new(_root, TaskName);

    // CA2000 cannot trace either disposal here: WebViewEnvironmentProvider is a deliberate
    // app-wide singleton never disposed per-tab in production either, and TerminalViewModel's
    // ownership passes into the returned TaskTabViewModel, whose own Dispose() disposes it.
#pragma warning disable CA2000
    private TaskTabViewModel Create(IWorkflowOrchestrator? orchestrator = null)
    {
        var terminal = new TerminalViewModel(
            new WebViewEnvironmentProvider(),
            new ConPtySessionFactory(),
            Dispatcher.CurrentDispatcher);

        return new TaskTabViewModel(
            new TaskFolderService(),
            orchestrator ?? new StubOrchestrator(),
            _settings,
            _store,
            new StubDirectoryPicker(),
            terminal,
            folderDebounce: TimeSpan.Zero,
            []);
    }
#pragma warning restore CA2000

    private sealed class StubOrchestrator : IWorkflowOrchestrator
    {
        public Task RunAsync(WorkflowRunRequest request, CancellationToken cancellationToken) =>
            Task.Delay(Timeout.Infinite, cancellationToken);
    }

    /// <summary>Records every run; each one lasts until it is cancelled.</summary>
    private sealed class RecordingOrchestrator : IWorkflowOrchestrator
    {
        public List<WorkflowRunRequest> Requests { get; } = [];

        public Task RunAsync(WorkflowRunRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    private sealed class StubDirectoryPicker : IDirectoryPickerService
    {
        public string? PickDirectory(string? initialDirectory, string title = IDirectoryPickerService.DefaultTitle) => null;
    }

    private static void WriteArtefact(string path)
    {
        File.WriteAllText(path, "inhalt");
        File.SetLastWriteTimeUtc(path, (Stamp - TimeSpan.FromMinutes(10)).UtcDateTime);
    }

    /// <summary>
    /// Seeds a journal of the given mode with the given statuses in pipeline order. Spec and plan are
    /// written when Specification is Completed, so reconciliation keeps it.
    /// </summary>
    private TaskState SeedJournal(ReviewMode mode, params PhaseStatus[] statuses)
    {
        var paths = Paths;
        Directory.CreateDirectory(paths.TaskDirectory);

        var state = new TaskState { TaskDescription = "d", UpdatedUtc = Stamp, ReviewMode = mode };
        var pipeline = PhasePipeline.For(mode);
        for (var i = 0; i < pipeline.Count; i++)
        {
            state.Phases.Add(new TaskPhaseState(
                pipeline[i],
                statuses[i],
                statuses[i] is PhaseStatus.Completed or PhaseStatus.Skipped ? Stamp : null));
        }

        if (statuses[0] == PhaseStatus.Completed)
        {
            WriteArtefact(paths.SpecAbsolute);
            WriteArtefact(paths.PlanAbsolute);
        }

        _store.Seed(paths, state);
        return state;
    }

    /// <summary>A journal of the given mode in which only Specification is done.</summary>
    private TaskState SeedSpecificationDone(ReviewMode mode)
    {
        var statuses = Enumerable.Repeat(PhaseStatus.Pending, PhasePipeline.For(mode).Count).ToArray();
        statuses[0] = PhaseStatus.Completed;
        return SeedJournal(mode, statuses);
    }

    // Typing the task name into a fresh tab runs the folder sync at once (debounce zero).
    private void TypeName(TaskTabViewModel vm)
    {
        vm.WorkingDirectory = _root;
        vm.TaskName = TaskName;
    }

    private void LoadRecovered(TaskTabViewModel vm, TaskState state, WorkflowPhase? resume) =>
        vm.LoadForResume(new RecoverableTask(Paths, state, resume));

    private PhaseStatus StatusOf(TaskTabViewModel vm, WorkflowPhase phase) =>
        vm.Phases.Single(p => p.Phase == phase).Status;

    // --- Toggle write -------------------------------------------------------------------------

    [StaFact]
    public void Toggle_TaskWithJournal_SavesTheModeAtOnce()
    {
        // Arrange
        SeedJournal(ReviewMode.Review, Enumerable.Repeat(PhaseStatus.Pending, 5).ToArray());
        using var vm = Create();
        TypeName(vm);

        // Act
        vm.IsChallengeMode = true;

        // Assert
        var write = Assert.Single(_store.ReviewModes);
        Assert.Equal(ReviewMode.Challenge, write.Mode);
        Assert.Equal(ReviewMode.Challenge, _store.TryLoad(Paths)!.ReviewMode); // seeded above
        Assert.NotEqual(RevertMessage, vm.InfoMessage);
    }

    [StaFact]
    public void Toggle_TaskWithoutJournal_WritesNothing()
    {
        // Arrange
        using var vm = Create();
        TypeName(vm);

        // Act
        vm.IsChallengeMode = true;

        // Assert
        Assert.Empty(_store.ReviewModes);
        Assert.Null(_store.TryLoad(Paths));
    }

    [StaFact]
    public void Toggle_ResumableTaskAtSimplifier_ResumePhaseBecomesReconstruction()
    {
        // Arrange
        SeedSpecificationDone(ReviewMode.Review);
        using var vm = Create();
        TypeName(vm);
        var before = vm.ResumePhase;

        // Act
        vm.IsChallengeMode = true;

        // Assert
        Assert.Equal(WorkflowPhase.Simplifier, before);
        Assert.Equal(WorkflowPhase.Reconstruction, vm.ResumePhase);
        Assert.Equal(PhaseStatus.Completed, StatusOf(vm, WorkflowPhase.Specification));
    }

    // --- D12: a dropped toggle write reverts ---------------------------------------------------

    [WpfFact]
    public void Toggle_StoreDropsTheWrite_RevertsSwitchIndicatorsAndKeepsResumePhase()
    {
        // Arrange - a fresh tab names a Review task resumable at Vereinfachen.
        SeedSpecificationDone(ReviewMode.Review);
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        TypeName(vm);
        _store.DropReviewModeWrites = true;

        // Act
        vm.IsChallengeMode = true;
        var message = vm.InfoMessage;
        var switchAfterToggle = vm.IsChallengeMode;
        var indicators = vm.Phases.Select(p => p.Phase).ToArray();
        var resume = vm.ResumePhase;
        vm.StartWorkflowCommand.Execute(null);

        // Assert
        Assert.Equal(ReviewMode.Challenge, _store.ReviewModes[0].Mode);
        Assert.False(switchAfterToggle);
        Assert.Equal(PhasePipeline.For(ReviewMode.Review), indicators);
        Assert.Equal(WorkflowPhase.Simplifier, resume);
        Assert.Equal(RevertMessage, message, StringComparer.Ordinal);
        var request = Assert.Single(orchestrator.Requests);
        Assert.Equal(WorkflowPhase.Simplifier, request.StartPhase);
        Assert.Equal(ReviewMode.Review, request.Mode!()); // the tab always passes the delegate
    }

    [WpfFact]
    public void Toggle_RecoveredTabStoreDropsTheWrite_RevertsSwitchIndicatorsAndKeepsResumePhase()
    {
        // Arrange - a recovered tab (LoadForResume) skips the journal refresh at Continue.
        var state = SeedSpecificationDone(ReviewMode.Review);
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        LoadRecovered(vm, state, WorkflowPhase.Simplifier);
        _store.DropReviewModeWrites = true;

        // Act
        vm.IsChallengeMode = true;
        var message = vm.InfoMessage;
        var switchAfterToggle = vm.IsChallengeMode;
        var indicators = vm.Phases.Select(p => p.Phase).ToArray();
        var resume = vm.ResumePhase;
        vm.StartWorkflowCommand.Execute(null);

        // Assert
        Assert.True(vm.IsRecovered);
        Assert.Equal(ReviewMode.Challenge, _store.ReviewModes[0].Mode);
        Assert.False(switchAfterToggle);
        Assert.Equal(PhasePipeline.For(ReviewMode.Review), indicators);
        Assert.Equal(WorkflowPhase.Simplifier, resume);
        Assert.Equal(RevertMessage, message, StringComparer.Ordinal);
        var request = Assert.Single(orchestrator.Requests);
        Assert.Equal(WorkflowPhase.Simplifier, request.StartPhase);
        Assert.Equal(ReviewMode.Review, request.Mode!()); // the tab always passes the delegate
    }

    [WpfFact]
    public void Toggle_RecoveredTabResumedAtSimplifier_ContinueStartsAtReconstruction()
    {
        // Arrange
        var state = SeedSpecificationDone(ReviewMode.Review);
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        LoadRecovered(vm, state, WorkflowPhase.Simplifier);

        // Act
        vm.IsChallengeMode = true;
        vm.StartWorkflowCommand.Execute(null);

        // Assert
        Assert.NotEqual(RevertMessage, vm.InfoMessage);
        var request = Assert.Single(orchestrator.Requests);
        Assert.Equal(WorkflowPhase.Reconstruction, request.StartPhase);
        Assert.Equal(ReviewMode.Challenge, request.Mode!()); // the tab always passes the delegate
        Assert.Equal(PhaseStatus.Completed, StatusOf(vm, WorkflowPhase.Specification));
        Assert.Equal(ReviewMode.Challenge, _store.TryLoad(Paths)!.ReviewMode); // seeded above
    }

    // --- Start guard ---------------------------------------------------------------------------

    [WpfTheory]
    [InlineData(ReviewMode.Challenge, WorkflowPhase.Simplifier, PhaseStatus.Completed, WorkflowPhase.Reconstruction)]
    [InlineData(ReviewMode.Challenge, WorkflowPhase.Simplifier, PhaseStatus.Skipped, WorkflowPhase.Reconstruction)]
    [InlineData(ReviewMode.Challenge, WorkflowPhase.Review, PhaseStatus.Pending, WorkflowPhase.Specification)]
    [InlineData(ReviewMode.Review, WorkflowPhase.Attack, PhaseStatus.Completed, WorkflowPhase.Simplifier)]
    [InlineData(ReviewMode.Review, WorkflowPhase.Reconstruction, PhaseStatus.Pending, WorkflowPhase.Specification)]
    public void StartWorkflow_StartPhaseOutsideThePipeline_IsReDerived(
        ReviewMode mode,
        WorkflowPhase resume,
        PhaseStatus specification,
        WorkflowPhase expected)
    {
        // Arrange - a recovered task whose resume phase belongs to the other pipeline.
        var statuses = Enumerable.Repeat(PhaseStatus.Pending, PhasePipeline.For(mode).Count).ToArray();
        statuses[0] = specification;
        var state = SeedJournal(mode, statuses);
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        LoadRecovered(vm, state, resume);

        // Act
        vm.StartWorkflowCommand.Execute(null);

        // Assert
        var request = Assert.Single(orchestrator.Requests);
        Assert.Equal(expected, request.StartPhase);
        Assert.Contains(request.StartPhase, PhasePipeline.For(request.Mode!())); // the tab always passes the delegate
        Assert.True(vm.IsRunning);
    }

    [WpfFact]
    public void StartWorkflow_ChallengeMode_SavesTheModeAndHandsTheRunADelegateOverTheSwitch()
    {
        // Arrange - no journal yet: the toggle writes nothing, the start does.
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        TypeName(vm);
        vm.IsChallengeMode = true;
        var writesBeforeStart = _store.ReviewModes.Count;

        // Act
        vm.StartWorkflowCommand.Execute(null);
        var request = Assert.Single(orchestrator.Requests);
        var modeAtStart = request.Mode!(); // the tab always passes the delegate
        vm.IsChallengeMode = false;

        // Assert
        Assert.Equal(0, writesBeforeStart);
        Assert.Equal(ReviewMode.Challenge, _store.ReviewModes[0].Mode);
        Assert.Equal(ReviewMode.Challenge, modeAtStart);
        Assert.Equal(ReviewMode.Review, request.Mode!()); // the tab always passes the delegate
        Assert.Equal(WorkflowPhase.Specification, request.StartPhase);
    }

    // --- The journal's mode wins ---------------------------------------------------------------

    [StaFact]
    public void LoadForResume_ChallengeJournal_SetsTheSwitchWithoutWritingBack()
    {
        // Arrange
        var state = SeedSpecificationDone(ReviewMode.Challenge);
        using var vm = Create();

        // Act
        LoadRecovered(vm, state, WorkflowPhase.Reconstruction);

        // Assert
        Assert.True(vm.IsChallengeMode);
        Assert.Empty(_store.ReviewModes);
        Assert.Equal(PhasePipeline.For(ReviewMode.Challenge), vm.Phases.Select(p => p.Phase));
        Assert.Equal(PhaseStatus.Completed, vm.Phases[0].Status);
        Assert.All(vm.Phases.Skip(1), p => Assert.Equal(PhaseStatus.Pending, p.Status));
        Assert.Equal(WorkflowPhase.Reconstruction, vm.ResumePhase);
    }

    [StaFact]
    public void SyncFolder_FinishedChallengeJournal_TabAdoptsTheMode()
    {
        // Arrange - every Challenge phase done, with every report on disk.
        SeedJournal(ReviewMode.Challenge, Enumerable.Repeat(PhaseStatus.Completed, 7).ToArray());
        var paths = Paths;
        WriteArtefact(paths.ReconstructionAbsolute);
        WriteArtefact(paths.AttackAbsolute);
        WriteArtefact(paths.RefutationAbsolute);
        WriteArtefact(paths.ResolutionAbsolute);
        WriteArtefact(paths.SimplifiedAbsolute);
        WriteArtefact(paths.DoneAbsolute);
        using var vm = Create();

        // Act
        TypeName(vm);

        // Assert
        Assert.True(vm.IsChallengeMode);
        Assert.Null(vm.ResumePhase);
        Assert.Empty(_store.ReviewModes);
        Assert.Equal(PhasePipeline.For(ReviewMode.Challenge), vm.Phases.Select(p => p.Phase));
    }

    [StaFact]
    public void SyncFolder_JournalInChallengeMode_TabAdoptsTheMode()
    {
        // Arrange
        SeedSpecificationDone(ReviewMode.Challenge);
        using var vm = Create();

        // Act
        TypeName(vm);

        // Assert
        Assert.True(vm.IsChallengeMode);
        Assert.Empty(_store.ReviewModes);
        Assert.Equal(PhasePipeline.For(ReviewMode.Challenge), vm.Phases.Select(p => p.Phase));
        Assert.Equal(PhaseStatus.Completed, vm.Phases[0].Status);
        Assert.Equal(WorkflowPhase.Reconstruction, vm.ResumePhase);
    }
}
