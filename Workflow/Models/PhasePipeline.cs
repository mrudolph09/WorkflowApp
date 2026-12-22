namespace Workflow.Models;

/// <summary>
/// The ordered phases of each <see cref="ReviewMode"/>. This is the only place that defines an order;
/// <see cref="PhaseCatalog.All"/> is a lookup table indexed by the enum value.
/// </summary>
public static class PhasePipeline
{
    private static readonly WorkflowPhase[] ReviewPipeline =
    [
        WorkflowPhase.Specification,
        WorkflowPhase.Simplifier,
        WorkflowPhase.Review,
        WorkflowPhase.ResolveReview,
        WorkflowPhase.Implementation,
    ];

    private static readonly WorkflowPhase[] ChallengePipeline =
    [
        WorkflowPhase.Specification,
        WorkflowPhase.Reconstruction,
        WorkflowPhase.Attack,
        WorkflowPhase.Refutation,
        WorkflowPhase.ChallengeResolution,
        WorkflowPhase.ChallengeSimplifier,
        WorkflowPhase.Implementation,
    ];

    /// <summary>The phases of a mode, in the order they run.</summary>
    /// <param name="mode">The task's review mode.</param>
    /// <returns>The ordered phase list of that mode.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> is not a defined value.</exception>
    public static IReadOnlyList<WorkflowPhase> For(ReviewMode mode) => mode switch
    {
        ReviewMode.Review => ReviewPipeline,
        ReviewMode.Challenge => ChallengePipeline,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    /// <summary>The phase after <paramref name="phase"/> in the pipeline of <paramref name="mode"/>.</summary>
    /// <param name="mode">The task's review mode.</param>
    /// <param name="phase">The current phase.</param>
    /// <returns>The next phase, or null when <paramref name="phase"/> is the last one or not in the pipeline.</returns>
    public static WorkflowPhase? Next(ReviewMode mode, WorkflowPhase phase)
    {
        var pipeline = For(mode);
        var index = IndexOf(pipeline, phase);

        return index < 0 || index == pipeline.Count - 1 ? null : pipeline[index + 1];
    }

    /// <summary>
    /// The phases <c>Implementierung beginnen</c> may skip: the pipeline without its first and last phase.
    /// </summary>
    /// <param name="mode">The task's review mode.</param>
    /// <returns>The skippable phases, in pipeline order.</returns>
    public static IReadOnlyList<WorkflowPhase> Skippable(ReviewMode mode)
    {
        var pipeline = For(mode);

        return pipeline.Skip(1).Take(pipeline.Count - 2).ToArray();
    }

    /// <summary>Whether <paramref name="phase"/> is one of the five Challenge phases (selects the token set).</summary>
    /// <param name="phase">The phase to classify.</param>
    /// <returns>True for Reconstruction, Attack, Refutation, ChallengeResolution and ChallengeSimplifier.</returns>
    public static bool IsChallengePhase(WorkflowPhase phase) => phase is WorkflowPhase.Reconstruction
        or WorkflowPhase.Attack
        or WorkflowPhase.Refutation
        or WorkflowPhase.ChallengeResolution
        or WorkflowPhase.ChallengeSimplifier;

    private static int IndexOf(IReadOnlyList<WorkflowPhase> pipeline, WorkflowPhase phase)
    {
        for (var i = 0; i < pipeline.Count; i++)
        {
            if (pipeline[i] == phase)
            {
                return i;
            }
        }

        return -1;
    }
}
