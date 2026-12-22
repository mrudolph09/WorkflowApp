namespace Workflow.Models;

/// <summary>
/// The phase definitions of both review modes: a lookup table indexed by the enum value, not an
/// order. The order of each mode comes from <see cref="PhasePipeline"/>.
/// </summary>
public static class PhaseCatalog
{
    // Full path: this is where CodexUpdateService's standalone installer puts the CLI, so the
    // review runs the binary the app keeps current - not whichever `codex` (npm, bun) is first
    // on PATH.
    // --no-daemon: the background server is a detached process without a console, so every
    // PowerShell it spawns flashes its own window; its pid file also outlives a reboot, and once
    // Windows hands that pid to a protected process (lsass) `codex` dies with "failed to open
    // daemon process: Zugriff verweigert (os error 5)" before the review ever starts.
    private const string CodexLauncher =
        @"& ""$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe"" --yolo --no-daemon";

    /// <summary>
    /// All ten definitions, each at the index of its <see cref="WorkflowPhase"/> value. A lookup
    /// table, not an order: walk <see cref="PhasePipeline.For"/> to run phases in sequence.
    /// </summary>
    public static IReadOnlyList<PhaseDefinition> All { get; } =
    [
        new PhaseDefinition(
            WorkflowPhase.Specification, "Spezifikation", "yo", "initial_prompt.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        // The simplifier edits spec and plan in place over many writes, so their hashes cannot say
        // when it is finished. Its report, written as the very last action, is the completion marker.
        new PhaseDefinition(
            WorkflowPhase.Simplifier, "Vereinfachen", "yo", "simplifier_prompt.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        // RetryUntilEvidence: Codex redraws on every Enter, so output proves nothing; Enter is
        // repeated until its working footer appears or its paste placeholder leaves the composer.
        new PhaseDefinition(
            WorkflowPhase.Review,
            "Review",
            CodexLauncher,
            "review_prompt.md",
            CompletionRule.FilesExist,
            PromptSubmissionMode.RetryUntilEvidence),
        new PhaseDefinition(
            WorkflowPhase.ResolveReview, "Review umsetzen", "yo", "resolve_review_prompt.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        new PhaseDefinition(
            WorkflowPhase.Implementation, "Implementierung", "yo", "implementation_prompt.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        // The five Challenge phases (WF_CHALLENGE spec 6.1). Each writes exactly one report as its
        // last action, so FilesExist on that report is the completion rule; the two Codex steps are
        // submitted like the Review.
        new PhaseDefinition(
            WorkflowPhase.Reconstruction, "Rekonstruktion", "yo", "challenge_1_reconstruction.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        new PhaseDefinition(
            WorkflowPhase.Attack, "Angriff", CodexLauncher, "challenge_2_attack.md", CompletionRule.FilesExist,
            PromptSubmissionMode.RetryUntilEvidence),
        new PhaseDefinition(
            WorkflowPhase.Refutation, "Widerlegung", "yo", "challenge_3_refutation.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
        new PhaseDefinition(
            WorkflowPhase.ChallengeResolution, "Resolvement", CodexLauncher, "challenge_4_resolution.md", CompletionRule.FilesExist,
            PromptSubmissionMode.RetryUntilEvidence),
        new PhaseDefinition(
            WorkflowPhase.ChallengeSimplifier, "Vereinfachen", "yo", "challenge_5_simplifier.md", CompletionRule.FilesExist,
            PromptSubmissionMode.PositiveEvidence),
    ];

    /// <summary>Looks up a single phase definition.</summary>
    /// <param name="phase">The phase to look up.</param>
    /// <returns>The matching definition.</returns>
    public static PhaseDefinition For(WorkflowPhase phase) => All[(int)phase];
}
