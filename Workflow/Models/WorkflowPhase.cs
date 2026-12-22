namespace Workflow.Models;

/// <summary>
/// One of the stations of a workflow pipeline. The value is the phase's index in
/// <see cref="PhaseCatalog.All"/>, which is a lookup table, not an order: the order of each
/// <see cref="ReviewMode"/> comes from <see cref="PhasePipeline"/>. Journals store the name, so
/// renumbering is safe on disk.
/// </summary>
public enum WorkflowPhase
{
    /// <summary>Station 1 - Spezifikation.</summary>
    Specification = 0,

    /// <summary>Station 2 - Vereinfachen: cuts the fresh spec and plan down before the review.</summary>
    Simplifier = 1,

    /// <summary>Station 3 - Review.</summary>
    Review = 2,

    /// <summary>Station 4 - Review umsetzen.</summary>
    ResolveReview = 3,

    /// <summary>Station 5 - Implementierung.</summary>
    Implementation = 4,

    /// <summary>Challenge step 1 - Rekonstruktion: builds the test frame from the task, not from the spec.</summary>
    Reconstruction = 5,

    /// <summary>Challenge step 2 - Angriff: attacks spec and plan (Codex).</summary>
    Attack = 6,

    /// <summary>Challenge step 3 - Widerlegung: tries to refute the attack findings.</summary>
    Refutation = 7,

    /// <summary>Challenge step 4 - Resolvement: changes spec and plan for the findings that survived (Codex).</summary>
    ChallengeResolution = 8,

    /// <summary>Challenge step 5 - Vereinfachen: cuts spec and plan down after the Resolvement.</summary>
    ChallengeSimplifier = 9,
}

/// <summary>Visual state of a single phase indicator.</summary>
public enum PhaseStatus
{
    /// <summary>Grey - the phase has not started.</summary>
    Pending,

    /// <summary>Yellow - the phase is running.</summary>
    Active,

    /// <summary>Green - the phase finished.</summary>
    Completed,

    /// <summary>
    /// Blue-grey - the user moved past the phase with <c>Implementierung beginnen</c> before it ran
    /// to completion. It counts as done for resuming, but it never happened (Workflow_LoadFix spec
    /// section 7).
    /// </summary>
    Skipped,
}

/// <summary>How the orchestrator decides that a phase is finished.</summary>
public enum CompletionRule
{
    /// <summary>Every watched path exists and is non-empty.</summary>
    FilesExist,

    /// <summary>At least one watched path differs from its baseline hash.</summary>
    AnyContentChanged,

    /// <summary>Every watched path differs from its baseline hash.</summary>
    AllContentChanged,
}
