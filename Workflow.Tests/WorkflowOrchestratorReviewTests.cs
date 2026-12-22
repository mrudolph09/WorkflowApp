using System.IO;
using System.Text;
using Workflow.Models;
using Workflow.Services;
using Workflow.Tests.Fakes;

namespace Workflow.Tests;

public sealed partial class WorkflowOrchestratorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ResolveReview_CancellationAndManualCompletionPreserveTheirSemantics(bool manual)
    {
        var terminal = new FakeTerminalController();
        terminal.ReadyGate.SetResult();
        var signal = new ManualPhaseSignal();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var run = CreateOrchestrator().RunAsync(
            CreateRequest(terminal, signal) with { StartPhase = WorkflowPhase.ResolveReview }, cts.Token);
        await WaitUntil(() => terminal.Pasted.Count >= 1, cts.Token);
        if (manual)
        {
            signal.Signal();
            await WaitForPhaseAsync(WorkflowPhase.Implementation, cts.Token);
        }

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.False(File.Exists(_paths.ReviewResolutionAbsolute));
        Assert.Equal(manual, _progress.Any(p => p.Phase == WorkflowPhase.ResolveReview && p.Status == PhaseStatus.Completed));
        Assert.True(terminal.DisposeCount >= 1);
    }

    [Fact]
    public async Task ResolveReview_DocumentEditsAndTemporaryOrEmptyReportsWaitForFinalPublication()
    {
        var terminal = new FakeTerminalController();
        terminal.ReadyGate.SetResult();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var report = Path.Combine(_paths.TaskDirectory, "demo-review-resolution.md");
        var run = CreateOrchestrator().RunAsync(
            CreateRequest(terminal, new ManualPhaseSignal()) with { StartPhase = WorkflowPhase.ResolveReview }, cts.Token);
        try
        {
            await WaitUntil(() => terminal.Pasted.Count >= 1, cts.Token);
            WriteArtifacts(_paths.SpecAbsolute);
            await Task.Delay(150, cts.Token);
            WriteArtifacts(_paths.PlanAbsolute);
            await Task.Delay(150, cts.Token);
            WriteArtifacts(_paths.SpecAbsolute);
            await File.WriteAllTextAsync(report + ".tmp", "Completed", cts.Token);
            await File.WriteAllTextAsync(report, string.Empty, cts.Token);
            await Task.Delay(200, cts.Token);
            Assert.Single(terminal.StartedSessions);
            Assert.DoesNotContain(_progress, p => p.Phase == WorkflowPhase.ResolveReview && p.Status == PhaseStatus.Completed);
            File.Move(report + ".tmp", report, overwrite: true);
            await WaitForPhaseAsync(WorkflowPhase.Implementation, cts.Token);
        }
        finally
        {
            await cts.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        }
    }

    [Theory]
    [InlineData(WorkflowPhase.Review, "demo-review.md")]
    [InlineData(WorkflowPhase.ResolveReview, "demo-review-resolution.md")]
    public async Task ReviewReports_StaleReportIsDeletedBeforeLaunch(WorkflowPhase phase, string name)
    {
        var report = Path.Combine(_paths.TaskDirectory, name);
        await File.WriteAllTextAsync(report, "Old report");
        SeedCompletedReviewJournal();
        var store = new ReportObservingStateStore(_state, [report]);
        var terminal = new FakeTerminalController();
        terminal.ReadyGate.SetResult();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var run = CreateOrchestrator(state: store).RunAsync(
            CreateRequest(terminal, new ManualPhaseSignal()) with { StartPhase = phase }, cts.Token);
        try
        {
            await WaitUntil(() => terminal.Pasted.Count >= 1, cts.Token);
            Assert.False(File.Exists(report));
            Assert.Empty(Assert.Single(store.ExistingAtReplace));
            Assert.Single(terminal.StartedSessions);
        }
        finally
        {
            await cts.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        }
    }

    [Theory]
    [InlineData(WorkflowPhase.Review, "demo-review.md", false)]
    [InlineData(WorkflowPhase.Review, "demo-review.md", true)]
    [InlineData(WorkflowPhase.ResolveReview, "demo-review-resolution.md", false)]
    [InlineData(WorkflowPhase.ResolveReview, "demo-review-resolution.md", true)]
    public async Task ReviewReports_UndeletableReportStopsBeforeLaunch(WorkflowPhase phase, string name, bool readOnly)
    {
        var report = Path.Combine(_paths.TaskDirectory, name);
        await File.WriteAllTextAsync(report, "Old report");
        SeedCompletedReviewJournal();
        using var locked = readOnly ? null : File.Open(report, FileMode.Open, FileAccess.Read, FileShare.None);
        if (readOnly)
        {
            File.SetAttributes(report, FileAttributes.ReadOnly);
        }

        try
        {
            var terminal = new FakeTerminalController();
            terminal.ReadyGate.SetResult();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var error = await Assert.ThrowsAsync<IOException>(() => CreateOrchestrator().RunAsync(
                CreateRequest(terminal, new ManualPhaseSignal()) with { StartPhase = phase }, cts.Token));
            Assert.Contains(report, error.Message, StringComparison.Ordinal);
            Assert.Contains("Workflow fortsetzen", error.Message, StringComparison.Ordinal);
            Assert.Empty(terminal.StartedSessions);
            Assert.Empty(_state.Replacements);
            Assert.Empty(_state.Recorded);
            Assert.All(_state.TryLoad(_paths)!.Phases, entry => Assert.Equal(PhaseStatus.Completed, entry.Status));
        }
        finally
        {
            if (readOnly)
            {
                File.SetAttributes(report, FileAttributes.Normal);
            }
        }
    }

    private void SeedCompletedReviewJournal()
    {
        var journal = new TaskState { TaskDescription = "task" };
        foreach (var phase in PhasePipeline.For(ReviewMode.Review))
        {
            journal.Phases.Add(new TaskPhaseState(phase, PhaseStatus.Completed, DateTimeOffset.UtcNow.AddMinutes(-1)));
        }

        _state.Seed(_paths, journal);
    }

    // --- File handoff for Codex phases (WF_REVIEWFIX) ---------------------------------------

    private const string HandoffDescription = "Zeile eins äöüß\r\nZeile \"zwei\"";

    /// <summary>A Codex terminal whose composer shows <paramref name="composerText"/> after the paste; the first Enter starts work.</summary>
    private static FakeTerminalController CreateCodexHandoffTerminal(Func<FakeTerminalController, string> composerText)
    {
        var terminal = new FakeTerminalController { CurrentSnapshot = CodexIdleScreen };
        terminal.OnPaste = () =>
        {
            terminal.CurrentSnapshot = composerText(terminal);
            terminal.EmitOutput();
        };
        terminal.OnCarriageReturn = () =>
        {
            terminal.CurrentSnapshot = CodexWorkingScreen;
            terminal.EmitOutput();
        };

        return terminal;
    }

    [Fact]
    public async Task RunSession_RetryUntilEvidence_PastesAOneLinePointerToAFileHoldingTheRenderedPrompt()
    {
        // Arrange
        var terminal = CreateCodexHandoffTerminal(CodexTextScreen);
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports, WorkflowPhase.Review) with { TaskDescription = HandoffDescription };
        var expected = new PromptTemplateService(_promptDir).Render("review_prompt.md", PromptVariables.For(_paths, HandoffDescription));
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => terminal.CarriageReturnCount >= 1, cts.Token);
        var file = PromptFileOf(terminal.Pasted[0]);
        Assert.NotNull(file);

        // Act - the file is deleted when the session ends, so everything about it is read first.
        var pasted = terminal.Pasted.ToArray();
        var pastedCount = pasted.Length;
        var directory = Path.GetDirectoryName(file);
        var content = await File.ReadAllBytesAsync(file, cts.Token);
        WriteArtifacts(_paths.ReviewAbsolute);
        await WaitUntil(() => terminal.StartedSessions.Count >= 2, cts.Token);

        // Assert
        Assert.Equal(1, pastedCount);
        Assert.Equal(
            $"Read the file \"{file}\" completely and follow the instructions in it exactly. That file is your task prompt for this session; do not modify or delete it.",
            pasted[0]);
        Assert.DoesNotContain('\r', pasted[0]);
        Assert.DoesNotContain('\n', pasted[0]);
        Assert.Equal(Path.Combine(Path.GetTempPath(), "Workflow", "prompts"), directory);
        Assert.False(file.StartsWith(AppStorage.Root, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(new UTF8Encoding(false).GetBytes(expected), content);
        Assert.False(HasUnconfirmedReport(reports));
        Assert.Equal(1, CarriageReturnsInFirstSession(terminal));

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task RunSession_RetryUntilEvidence_ArtefactEndsTheSession_DeletesThePromptFile()
    {
        // Arrange
        var terminal = CreateCodexHandoffTerminal(CodexTextScreen);
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports, WorkflowPhase.Review) with { TaskDescription = HandoffDescription };
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => terminal.CarriageReturnCount >= 1, cts.Token);
        var file = PromptFileOf(terminal.Pasted[0]);
        Assert.NotNull(file);

        // Act
        WriteArtifacts(_paths.ReviewAbsolute);
        await WaitUntil(() => terminal.StartedSessions.Count >= 2, cts.Token);

        // Assert
        Assert.False(File.Exists(file));

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task RunSession_RetryUntilEvidence_Cancelled_DeletesThePromptFile()
    {
        // Arrange
        var terminal = CreateCodexHandoffTerminal(CodexTextScreen);
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports, WorkflowPhase.Review) with { TaskDescription = HandoffDescription };
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => terminal.CarriageReturnCount >= 1, cts.Token);
        var file = PromptFileOf(terminal.Pasted[0]);
        Assert.NotNull(file);
        Assert.True(File.Exists(file));

        // Act
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        // Assert
        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task RunSession_PositiveEvidence_PastesTheRenderedPrompt()
    {
        // Arrange
        var terminal = CreateCodexHandoffTerminal(CodexTextScreen);
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports) with { TaskDescription = HandoffDescription };

        // Act
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => terminal.Pasted.Count >= 1, cts.Token);

        // Assert - the whole paste, not a marker inside it.
        Assert.Equal(
            new PromptTemplateService(_promptDir).Render("initial_prompt.md", PromptVariables.For(_paths, HandoffDescription)),
            terminal.Pasted[0]);

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task RunSession_RetryUntilEvidence_PointerOnlyPartlyOnScreen_SendsNoCarriageReturnUntilItIsComplete()
    {
        // Arrange - Codex has typed only the first letter of the pointer.
        var terminal = CreateCodexHandoffTerminal(_ => "› R\n100% context left");
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports, WorkflowPhase.Review) with { TaskDescription = HandoffDescription };
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => terminal.Pasted.Count >= 1, cts.Token);

        // Act 1 - 25 times the fixture's two 20 ms quiet periods.
        await Task.Delay(500, cts.Token);

        // Assert 1
        Assert.Equal(0, terminal.CarriageReturnCount);

        // Act 2 - the whole pointer, wrapped inside a word as Codex wraps it inside the path.
        var pointer = terminal.Pasted[0];
        terminal.CurrentSnapshot = "› " + pointer[..60] + "\n  " + pointer[60..150] + "\n  " + pointer[150..] + "\n100% context left";
        terminal.EmitOutput();
        await WaitUntil(() => terminal.CarriageReturnCount >= 1, cts.Token);
        WriteArtifacts(_paths.ReviewAbsolute);
        await WaitUntil(() => terminal.StartedSessions.Count >= 2, cts.Token);

        // Assert 2
        Assert.False(HasUnconfirmedReport(reports));
        Assert.Equal(1, CarriageReturnsInFirstSession(terminal));

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public async Task RunSession_RetryUntilEvidence_PointerNeverComplete_SendsNoCarriageReturnAndWarns()
    {
        // Arrange
        var terminal = CreateCodexHandoffTerminal(_ => "› R\n100% context left");
        var signal = new ManualPhaseSignal();
        var reports = new List<string?>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var request = CreatePromptRequest(terminal, signal, reports, WorkflowPhase.Review) with { TaskDescription = HandoffDescription };

        // Act - after the fixture's pasteSettleTimeoutMs of 3 s.
        var run = await StartPromptRunAsync(terminal, request, CodexEvidenceRules, cts.Token);
        await WaitUntil(() => HasUnconfirmedReport(reports), cts.Token);

        // Assert
        Assert.Equal(0, terminal.CarriageReturnCount);

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }
}
