using Workflow.Models;

namespace Workflow.Tests;

/// <summary>
/// Pins the ordered phase list of each <see cref="ReviewMode"/> (WF_CHALLENGE spec 6.1). The order lives here
/// and nowhere else: <see cref="PhaseCatalog.All"/> is a lookup table indexed by the enum value.
/// </summary>
public sealed class PhasePipelineTests
{
    [Fact]
    public void For_Review_IsTodaysFivePhasesInOrder()
    {
        // Arrange
        WorkflowPhase[] expected =
        [
            WorkflowPhase.Specification,
            WorkflowPhase.Simplifier,
            WorkflowPhase.Review,
            WorkflowPhase.ResolveReview,
            WorkflowPhase.Implementation,
        ];

        // Act
        var pipeline = PhasePipeline.For(ReviewMode.Review);

        // Assert
        Assert.Equal(expected, pipeline);
    }

    [Fact]
    public void For_Challenge_IsTheSevenPhasesInOrder()
    {
        // Arrange
        WorkflowPhase[] expected =
        [
            WorkflowPhase.Specification,
            WorkflowPhase.Reconstruction,
            WorkflowPhase.Attack,
            WorkflowPhase.Refutation,
            WorkflowPhase.ChallengeResolution,
            WorkflowPhase.ChallengeSimplifier,
            WorkflowPhase.Implementation,
        ];

        // Act
        var pipeline = PhasePipeline.For(ReviewMode.Challenge);

        // Assert
        Assert.Equal(expected, pipeline);
    }

    [Theory]
    [InlineData(ReviewMode.Review)]
    [InlineData(ReviewMode.Challenge)]
    public void Next_LastPhase_IsNull(ReviewMode mode)
    {
        // Arrange
        var last = PhasePipeline.For(mode)[^1];

        // Act
        var next = PhasePipeline.Next(mode, last);

        // Assert
        Assert.Null(next);
    }

    [Fact]
    public void Next_PhaseOfTheOtherMode_IsNull()
    {
        // Arrange
        const WorkflowPhase phase = WorkflowPhase.Attack;

        // Act
        var next = PhasePipeline.Next(ReviewMode.Review, phase);

        // Assert
        Assert.Null(next);
    }

    [Fact]
    public void Next_Challenge_AfterResolution_IsChallengeSimplifier()
    {
        // Arrange
        const WorkflowPhase phase = WorkflowPhase.ChallengeResolution;

        // Act
        var next = PhasePipeline.Next(ReviewMode.Challenge, phase);

        // Assert
        Assert.Equal(WorkflowPhase.ChallengeSimplifier, next);
    }

    [Fact]
    public void Next_Review_AfterSpecification_IsSimplifier()
    {
        // Arrange
        const WorkflowPhase phase = WorkflowPhase.Specification;

        // Act
        var next = PhasePipeline.Next(ReviewMode.Review, phase);

        // Assert
        Assert.Equal(WorkflowPhase.Simplifier, next);
    }

    [Fact]
    public void Skippable_Review_IsSimplifierReviewResolveReview()
    {
        // Arrange
        WorkflowPhase[] expected = [WorkflowPhase.Simplifier, WorkflowPhase.Review, WorkflowPhase.ResolveReview];

        // Act
        var skippable = PhasePipeline.Skippable(ReviewMode.Review);

        // Assert
        Assert.Equal(expected, skippable);
    }

    [Fact]
    public void Skippable_Challenge_IsReconstructionToChallengeSimplifier()
    {
        // Arrange
        WorkflowPhase[] expected =
        [
            WorkflowPhase.Reconstruction,
            WorkflowPhase.Attack,
            WorkflowPhase.Refutation,
            WorkflowPhase.ChallengeResolution,
            WorkflowPhase.ChallengeSimplifier,
        ];

        // Act
        var skippable = PhasePipeline.Skippable(ReviewMode.Challenge);

        // Assert
        Assert.Equal(expected, skippable);
    }

    [Theory]
    [InlineData(WorkflowPhase.Specification, false)]
    [InlineData(WorkflowPhase.Simplifier, false)]
    [InlineData(WorkflowPhase.Review, false)]
    [InlineData(WorkflowPhase.ResolveReview, false)]
    [InlineData(WorkflowPhase.Implementation, false)]
    [InlineData(WorkflowPhase.Reconstruction, true)]
    [InlineData(WorkflowPhase.Attack, true)]
    [InlineData(WorkflowPhase.Refutation, true)]
    [InlineData(WorkflowPhase.ChallengeResolution, true)]
    [InlineData(WorkflowPhase.ChallengeSimplifier, true)]
    public void IsChallengePhase_ReturnsTrueOnlyForTheFiveNewPhases(WorkflowPhase phase, bool expected)
    {
        // Arrange
        var value = phase;

        // Act
        var actual = PhasePipeline.IsChallengePhase(value);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void IsChallengePhase_CoversEveryEnumValue()
    {
        // Arrange
        var all = Enum.GetValues<WorkflowPhase>();

        // Act
        var challenge = all.Where(PhasePipeline.IsChallengePhase).ToList();

        // Assert - ten values, five of them new.
        Assert.Equal(10, all.Length);
        Assert.Equal(5, challenge.Count);
    }
}
