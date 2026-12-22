using System.IO;
using System.Text.RegularExpressions;
using Workflow.Services;

namespace Workflow.Tests;

/// <summary>
/// Pins the chain of the five shipped Challenge prompts (specification 9.1, plan Task 4): each prompt
/// uses exactly the tokens of its step, writes only its own report through a temporary file, hands its
/// output to the next step, and carries the ID, autonomy, working-tree and no-build rules verbatim.
/// </summary>
/// <remarks>
/// <para>
/// The tests read <c>Prompt\*.md</c> from the test output directory, i.e. the very files the build
/// copies next to the application. A red test here is a prompt defect: the prompt is corrected, the
/// test is never weakened (decision D-013).
/// </para>
/// <para>
/// Substring and fact checks run on the flattened text (every whitespace run collapsed to one space),
/// because the prompts wrap long literals (decision D-020); token and ID checks use the raw text.
/// </para>
/// </remarks>
public sealed class ChallengePromptContractTests
{
    private const string Reconstruction = "challenge_1_reconstruction.md";
    private const string Attack = "challenge_2_attack.md";
    private const string Refutation = "challenge_3_refutation.md";
    private const string Resolution = "challenge_4_resolution.md";
    private const string ChallengeSimplifier = "challenge_5_simplifier.md";

    /// <summary>
    /// The token pattern of <see cref="PromptTemplateService"/>, restated here on purpose: a test that
    /// borrowed the production regex could not notice the production regex changing.
    /// </summary>
    private const string TokenPattern = @"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)\}";

    /// <summary>The finding-ID sentence every one of the prompts 2 to 4 states identically (L-ID, spec 5.3).</summary>
    private const string IdSentence =
        "Befund-IDs: A-nn (Angriff, zweistellig ab A-01) und W-nn (Widerlegung, zweistellig ab W-01).";

    private const string HumanWaitingPattern =
        "(?i)frag mich|frag den (nutzer|benutzer|menschen)|warte auf|bei mir liegen|ask the user|wait for|for the reviewer|user approves|freigabe";

    private const string RenamePattern = @"(?i)\.tmp\b.{0,200}(benenne\b.{0,60}\bum\b|rename)";

    private const string IdPattern = @"\b(?<p>[A-Z])-(?<d>\d+)\b";

    /// <summary>The tokens every Challenge prompt uses besides its own output and further inputs.</summary>
    private static readonly string[] CommonTokens = ["spec_path", "plan_path", "taskbeschreibung"];

    /// <summary>The chain in pipeline order: file, own output token, further input tokens.</summary>
    private static readonly (string File, string Output, string[] Further)[] Steps =
    [
        (Reconstruction, "reconstruction_path", []),
        (Attack, "attack_path", ["reconstruction_path"]),
        (Refutation, "refutation_path", ["reconstruction_path", "attack_path"]),
        (Resolution, "resolution_path", ["reconstruction_path", "attack_path", "refutation_path"]),
        (ChallengeSimplifier, "simplified_path", ["resolution_path"]),
    ];

    private static string ShippedPromptDirectory => Path.Combine(AppContext.BaseDirectory, "Prompt");

    /// <summary>The five Challenge prompts.</summary>
    public static TheoryData<string> AllSteps() =>
        new(Reconstruction, Attack, Refutation, Resolution, ChallengeSimplifier);

    /// <summary>The prompts that must forbid builds and test runs (steps 1 to 3).</summary>
    public static TheoryData<string> Steps1To3() => new(Reconstruction, Attack, Refutation);

    /// <summary>The prompts that state the finding-ID sentence (steps 2 to 4).</summary>
    public static TheoryData<string> Steps2To4() => new(Attack, Refutation, Resolution);

    /// <summary>The prompts that may mention finding IDs (steps 2 to 5).</summary>
    public static TheoryData<string> Steps2To5() => new(Attack, Refutation, Resolution, ChallengeSimplifier);

    private static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(ShippedPromptDirectory, fileName));

    private static string Flatten(string text) =>
        Regex.Replace(text, @"\s+", " ", RegexOptions.CultureInvariant).Trim();

    /// <summary>
    /// The file with every whitespace run collapsed to one space, so a clause asserted here survives
    /// the prompt being re-wrapped at a different column.
    /// </summary>
    private static string ReadFlattened(string fileName) => Flatten(Read(fileName));

    private static List<string> TokensIn(string fileName) =>
        Regex
            .Matches(Read(fileName), TokenPattern, RegexOptions.CultureInvariant)
            .Select(m => m.Groups["name"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private static (string File, string Output, string[] Further) StepOf(string fileName) =>
        Steps.Single(s => s.File == fileName);

    /// <summary>
    /// The autonomy block read from the shipped <c>initial_prompt.md</c> (decision D-017): from the line
    /// starting with <c>Autonomous run:</c> up to and including the line starting with
    /// <c>- Other sessions</c>, each line flattened.
    /// </summary>
    private static List<string> AutonomyBlock()
    {
        var lines = Read("initial_prompt.md")
            .Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .ToList();
        var start = lines.FindIndex(l => l.StartsWith("Autonomous run:", StringComparison.Ordinal));
        Assert.True(start >= 0, "initial_prompt.md has no line starting with 'Autonomous run:'.");
        var end = lines.FindIndex(start, l => l.StartsWith("- Other sessions", StringComparison.Ordinal));
        Assert.True(end >= start, "initial_prompt.md has no line starting with '- Other sessions' after the block start.");
        return lines.GetRange(start, end - start + 1).Select(Flatten).ToList();
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_UsesExactlyTheTokensOfItsStep(string fileName)
    {
        // Arrange
        var step = StepOf(fileName);
        var expected = CommonTokens
            .Append(step.Output)
            .Concat(step.Further)
            .OrderBy(t => t, StringComparer.Ordinal)
            .ToList();

        // Act
        var actual = TokensIn(fileName).OrderBy(t => t, StringComparer.Ordinal).ToList();

        // Assert
        Assert.Equal(expected, actual);
        Assert.All(actual, token => Assert.Contains(token, PromptVariables.ChallengeNames));
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_WritesOnlyItsOwnReportThroughATemporaryFile(string fileName)
    {
        // Arrange
        var step = StepOf(fileName);
        var otherOutputs = Steps.Where(s => s.File != fileName).Select(s => s.Output).ToList();

        // Act
        var text = Read(fileName);

        // Assert
        Assert.Contains("{" + step.Output + "}.tmp", text, StringComparison.Ordinal);
        Assert.All(otherOutputs, other => Assert.DoesNotContain("{" + other + "}.tmp", text, StringComparison.Ordinal));
    }

    [Fact]
    public void Chain_OutputOfStepN_IsAnInputOfStepNPlusOne()
    {
        // Arrange
        var pairs = Enumerable.Range(0, Steps.Length - 1).Select(i => (Next: Steps[i + 1].File, Output: Steps[i].Output)).ToList();

        // Act
        var nextTokens = pairs.Select(p => (p.Output, Tokens: TokensIn(p.Next))).ToList();

        // Assert
        Assert.Equal(4, nextTokens.Count);
        Assert.All(nextTokens, p => Assert.Contains(p.Output, p.Tokens));
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_StatesTheRenameAfterTheTemporaryFile(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var match = Regex.IsMatch(text, RenamePattern, RegexOptions.CultureInvariant);

        // Assert
        Assert.True(match, $"{fileName} does not state the rename after writing the .tmp file.");
    }

    [Theory]
    [MemberData(nameof(Steps2To4))]
    public void IdSentence_IsIdenticalInSteps2To4(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var contains = text.Contains(IdSentence, StringComparison.Ordinal);

        // Assert
        Assert.True(contains, $"{fileName} does not contain the ID sentence verbatim.");
    }

    [Theory]
    [MemberData(nameof(Steps2To5))]
    public void Ids_UseOnlyTheTwoSchemas(string fileName)
    {
        // Arrange
        var text = Read(fileName);

        // Act
        var ids = Regex.Matches(text, IdPattern, RegexOptions.CultureInvariant).ToList();

        // Assert
        Assert.All(ids, id =>
        {
            Assert.Contains(id.Groups["p"].Value, new[] { "A", "W" });
            Assert.Equal(2, id.Groups["d"].Value.Length);
        });
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_CarriesTheAutonomyBlockInline(string fileName)
    {
        // Arrange
        var block = AutonomyBlock();

        // Act
        var text = ReadFlattened(fileName);

        // Assert
        Assert.Equal(7, block.Count);
        Assert.All(block, line => Assert.Contains(line, text, StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_NeverWaitsForAHuman(string fileName)
    {
        // Arrange
        var block = AutonomyBlock();
        var text = ReadFlattened(fileName);

        // Act
        var withoutBlock = block.Aggregate(text, (current, line) => current.Replace(line, " ", StringComparison.Ordinal));
        var hits = Regex
            .Matches(withoutBlock, HumanWaitingPattern, RegexOptions.CultureInvariant)
            .Select(m => m.Value)
            .ToList();

        // Assert
        Assert.Empty(hits);
    }

    [Theory]
    [MemberData(nameof(Steps1To3))]
    public void Steps1To3_ForbidBuildAndTestRuns(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var contains = text.Contains("Kein Build und kein Testlauf", StringComparison.OrdinalIgnoreCase);

        // Assert
        Assert.True(contains, $"{fileName} does not forbid builds and test runs.");
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_StatesTheWorkingTreeRule(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var namesGitDiff = text.Contains("git diff", StringComparison.Ordinal);
        var namesForeignChanges =
            text.Contains("fremde, uncommittete", StringComparison.Ordinal)
            || text.Contains("foreign uncommitted", StringComparison.Ordinal);

        // Assert
        Assert.True(namesGitDiff, $"{fileName} does not name git diff.");
        Assert.True(namesForeignChanges, $"{fileName} does not name foreign uncommitted changes.");
    }

    [Fact]
    public void ResolutionPrompt_StatesItsReportContract_ContainsEveryBindingLiteral()
    {
        // Arrange
        string[] required = ["## Challenge resolution", "## Decisions", "[VALUE-DECISION]", "ID-Abgleich", "Geschützte Ergänzungen"];

        // Act
        var text = ReadFlattened(Resolution);

        // Assert
        Assert.All(required, literal => Assert.Contains(literal, text, StringComparison.Ordinal));
    }

    [Fact]
    public void SimplifierPrompt_StatesItsProtectionContract_ContainsEveryBindingLiteral()
    {
        // Arrange
        string[] required = ["## Challenge resolution", "Geschützte Ergänzungen", "[VALUE-DECISION]", "Not applied"];

        // Act
        var text = ReadFlattened(ChallengeSimplifier);

        // Assert
        Assert.All(required, literal => Assert.Contains(literal, text, StringComparison.Ordinal));
        Assert.DoesNotContain("Open questions for the reviewer", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AttackPrompt_StatesItsCapAndShortForm_ContainsEveryBindingLiteral()
    {
        // Arrange
        string[] required = ["Höchstens 15 Befunde", "Kurzform", "keine Quote"];

        // Act
        var text = ReadFlattened(Attack);

        // Assert
        Assert.All(required, literal => Assert.Contains(literal, text, StringComparison.Ordinal));
        Assert.Contains("Kein wesentlicher Befund", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Prompt_DoesNotStartWithReview_FirstLineIsNoSlashCommand(string fileName)
    {
        // Arrange
        var text = Read(fileName);

        // Act
        var startsWithReview = text.TrimStart().StartsWith("/review", StringComparison.Ordinal);

        // Assert
        Assert.False(startsWithReview, $"{fileName} starts with /review.");
    }
}