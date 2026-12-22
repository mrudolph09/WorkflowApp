using System.ComponentModel;
using System.IO;
using System.Windows.Threading;
using Workflow.Models;
using Workflow.Services;
using Workflow.Terminal;
using Workflow.Tests.Fakes;
using Workflow.ViewModels;

namespace Workflow.Tests;

/// <remarks>
/// WF_CHALLENGE spec 7.3 (presentation part): the tab's review-mode switch, the indicators of the
/// mode's pipeline, the lock that keeps the switch editable only while nothing after Spezifikation has
/// run, the skip set of 'Implementierung beginnen' and the position-based indicator reset.
/// Persistence of the switch is not covered here (ST-015).
/// </remarks>
public sealed class TaskTabReviewModeTests : IDisposable
{
    private const string TaskName = "alpha";

    private static readonly DateTimeOffset Stamp = new(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);

    private readonly string _root;
    private readonly SettingsService _settings;
    private readonly FakeTaskStateStore _store = new();

    public TaskTabReviewModeTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "wf-mode-" + Guid.NewGuid().ToString("N"));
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

    private static void WriteArtefact(string path, TimeSpan beforeStamp)
    {
        File.WriteAllText(path, "inhalt");
        File.SetLastWriteTimeUtc(path, (Stamp - beforeStamp).UtcDateTime);
    }

    /// <summary>
    /// Journals the seven statuses in Challenge pipeline order and opens the task in the tab, as
    /// 'Task laden' does. Spec and plan are written when Specification is Completed.
    /// </summary>
    private void LoadChallenge(TaskTabViewModel vm, WorkflowPhase? resume, params PhaseStatus[] statuses)
    {
        var paths = Paths;
        Directory.CreateDirectory(paths.TaskDirectory);

        var state = new TaskState { TaskDescription = "d", UpdatedUtc = Stamp, ReviewMode = ReviewMode.Challenge };
        var pipeline = PhasePipeline.For(ReviewMode.Challenge);
        for (var i = 0; i < pipeline.Count; i++)
        {
            state.Phases.Add(new TaskPhaseState(
                pipeline[i],
                statuses[i],
                statuses[i] is PhaseStatus.Completed or PhaseStatus.Skipped ? Stamp : null));
        }

        if (statuses[0] == PhaseStatus.Completed)
        {
            WriteArtefact(paths.SpecAbsolute, TimeSpan.FromMinutes(10));
            WriteArtefact(paths.PlanAbsolute, TimeSpan.FromMinutes(10));
        }

        _store.Seed(paths, state);
        vm.LoadForResume(new RecoverableTask(paths, state, resume));
    }

    private static PhaseStatus[] AllChallenge(PhaseStatus status) =>
        Enumerable.Repeat(status, PhasePipeline.For(ReviewMode.Challenge).Count).ToArray();

    // --- Indicators per pipeline -------------------------------------------------------------

    [StaFact]
    public void NewTab_ShowsTheFiveReviewIndicators_AndTheSwitchIsEditable()
    {
        // Arrange
        using var vm = Create();

        // Act
        var phases = vm.Phases.Select(p => p.Phase).ToArray();

        // Assert
        Assert.False(vm.IsChallengeMode);
        Assert.Equal(PhasePipeline.For(ReviewMode.Review), phases);
        Assert.All(vm.Phases, p => Assert.Equal(PhaseStatus.Pending, p.Status));
        Assert.True(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsChallengeMode_SetTrue_RebuildsToTheSevenChallengeIndicators()
    {
        // Arrange
        using var vm = Create();

        // Act
        vm.IsChallengeMode = true;

        // Assert
        Assert.Equal(
            new[] { "Spezifikation", "Rekonstruktion", "Angriff", "Widerlegung", "Resolvement", "Vereinfachen", "Implementierung" },
            vm.Phases.Select(p => p.DisplayName));
        Assert.Equal(PhasePipeline.For(ReviewMode.Challenge), vm.Phases.Select(p => p.Phase));
        Assert.True(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsChallengeMode_SetBackToFalse_RebuildsToTheFiveReviewIndicators()
    {
        // Arrange
        using var vm = Create();
        vm.IsChallengeMode = true;

        // Act
        vm.IsChallengeMode = false;

        // Assert
        Assert.Equal(PhasePipeline.For(ReviewMode.Review), vm.Phases.Select(p => p.Phase));
    }

    [StaFact]
    public void IsChallengeMode_ToggledWhileSpecificationIsActive_KeepsItsActiveStatus()
    {
        // Arrange
        using var vm = Create();
        vm.ApplyProgress(new PhaseProgress(WorkflowPhase.Specification, PhaseStatus.Active));

        // Act
        vm.IsChallengeMode = true;

        // Assert
        Assert.Equal(PhaseStatus.Active, vm.Phases.Single(p => p.Phase == WorkflowPhase.Specification).Status);
        Assert.All(vm.Phases.Skip(1), p => Assert.Equal(PhaseStatus.Pending, p.Status));
        Assert.True(vm.IsReviewModeEditable);
    }

    // --- Lock --------------------------------------------------------------------------------

    [StaTheory]
    [InlineData(1, PhaseStatus.Active)]
    [InlineData(2, PhaseStatus.Completed)]
    [InlineData(4, PhaseStatus.Skipped)]
    [InlineData(3, PhaseStatus.Completed)]
    public void IsReviewModeEditable_LaterPhaseActiveCompletedOrSkipped_IsFalse(int index, PhaseStatus status)
    {
        // Arrange
        using var vm = Create();
        vm.Phases[0].Status = PhaseStatus.Completed;

        // Act
        vm.Phases[index].Status = status;

        // Assert
        Assert.False(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsReviewModeEditable_OnlySpecificationCompleted_IsTrue()
    {
        // Arrange
        using var vm = Create();

        // Act
        vm.Phases[0].Status = PhaseStatus.Completed;

        // Assert
        Assert.True(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsReviewModeEditable_RaisesPropertyChangedWhenAnIndicatorChanges()
    {
        // Arrange
        using var vm = Create();
        var raised = new List<string?>();
        ((INotifyPropertyChanged)vm).PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        // Act
        vm.Phases[1].Status = PhaseStatus.Active;

        // Assert
        Assert.Contains(nameof(TaskTabViewModel.IsReviewModeEditable), raised);
        Assert.False(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsReviewModeEditable_AfterRebuild_StillRaisesPropertyChanged()
    {
        // Arrange
        using var vm = Create();
        vm.IsChallengeMode = true;
        var raised = new List<string?>();
        ((INotifyPropertyChanged)vm).PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        // Act
        vm.Phases.Single(p => p.Phase == WorkflowPhase.Attack).Status = PhaseStatus.Active;

        // Assert
        Assert.Contains(nameof(TaskTabViewModel.IsReviewModeEditable), raised);
        Assert.False(vm.IsReviewModeEditable);
    }

    [StaFact]
    public void IsChallengeMode_Toggled_RaisesIsReviewModeEditable()
    {
        // Arrange
        using var vm = Create();
        var raised = new List<string?>();
        ((INotifyPropertyChanged)vm).PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        // Act
        vm.IsChallengeMode = true;

        // Assert
        Assert.Contains(nameof(TaskTabViewModel.IsChallengeMode), raised);
        Assert.Contains(nameof(TaskTabViewModel.IsReviewModeEditable), raised);
    }

    [StaFact]
    public void IsChallengeMode_RebuildDetachesTheOldIndicators()
    {
        // Arrange - the indicators the Review pipeline showed before the switch.
        using var vm = Create();
        var old = vm.Phases.ToArray();
        vm.IsChallengeMode = true;
        var raised = new List<string?>();
        ((INotifyPropertyChanged)vm).PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        // Act
        old[2].Status = PhaseStatus.Completed;

        // Assert - a detached indicator no longer reaches the tab.
        Assert.DoesNotContain(nameof(TaskTabViewModel.IsReviewModeEditable), raised);
        Assert.True(vm.IsReviewModeEditable);
    }

    [WpfFact]
    public void Restart_FinishedChallengeTask_UnlocksTheSwitchDuringSpecification()
    {
        // Arrange - every Challenge phase done: the switch is locked.
        using var vm = Create(new RecordingOrchestrator());
        vm.IsChallengeMode = true;
        LoadChallenge(vm, null, AllChallenge(PhaseStatus.Completed));
        var lockedBefore = vm.IsReviewModeEditable;

        // Act - 'Start workflow' restarts the finished task (no dialog service: it proceeds).
        vm.StartWorkflowCommand.Execute(null);
        vm.ApplyProgress(new PhaseProgress(WorkflowPhase.Specification, PhaseStatus.Active));

        // Assert
        Assert.False(lockedBefore);
        Assert.True(vm.IsRunning);
        Assert.Equal(PhaseStatus.Active, vm.Phases[0].Status);
        Assert.All(vm.Phases.Skip(1), p => Assert.Equal(PhaseStatus.Pending, p.Status));
        Assert.True(vm.IsReviewModeEditable);
    }

    // --- Skip set and reset ------------------------------------------------------------------

    [WpfFact]
    public async Task StartImplementation_ChallengeMode_SkipsReconstructionToChallengeSimplifier()
    {
        // Arrange - only the specification ran; Rekonstruktion is next.
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        vm.IsChallengeMode = true;
        var statuses = AllChallenge(PhaseStatus.Pending);
        statuses[0] = PhaseStatus.Completed;
        LoadChallenge(vm, WorkflowPhase.Reconstruction, statuses);

        // Act
        await vm.StartImplementationCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(PhasePipeline.Skippable(ReviewMode.Challenge), _store.SkipRequests[^1].Phases);
        var request = Assert.Single(orchestrator.Requests);
        Assert.Equal(WorkflowPhase.Implementation, request.StartPhase);
        Assert.Equal(
            new[]
            {
                PhaseStatus.Completed, PhaseStatus.Skipped, PhaseStatus.Skipped, PhaseStatus.Skipped,
                PhaseStatus.Skipped, PhaseStatus.Skipped, PhaseStatus.Pending,
            },
            vm.Phases.Select(p => p.Status));
    }

    [WpfFact]
    public void ResetPhaseIndicators_FromAPhase_ResetsByPositionInThePipeline()
    {
        // Arrange - every phase green, resumed at Angriff. By enum value Implementation (4) lies
        // before Attack (6); by position in the Challenge pipeline it lies after it.
        var orchestrator = new RecordingOrchestrator();
        using var vm = Create(orchestrator);
        vm.IsChallengeMode = true;
        LoadChallenge(vm, WorkflowPhase.Attack, AllChallenge(PhaseStatus.Completed));

        // Act
        vm.StartWorkflowCommand.Execute(null);

        // Assert
        Assert.Equal(WorkflowPhase.Attack, Assert.Single(orchestrator.Requests).StartPhase);
        Assert.Equal(
            new[]
            {
                PhaseStatus.Completed, PhaseStatus.Completed, PhaseStatus.Pending, PhaseStatus.Pending,
                PhaseStatus.Pending, PhaseStatus.Pending, PhaseStatus.Pending,
            },
            vm.Phases.Select(p => p.Status));
    }
}
