using System.IO;
using System.Text;
using System.Text.Json;
using Workflow.Models;

namespace Workflow.Tests;

/// <remarks>
/// The publication gate: an index candidate may only become <c>result.json</c> when every non-blank plan line
/// is covered and candidate, manifests and subtask folders agree.
/// </remarks>
public sealed class DecompositionGateTests : IDisposable
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _root;
    private readonly string _planPath;
    private readonly string _globalPath;
    private readonly SubtaskPaths _paths;

    public DecompositionGateTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "wf-gate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _planPath = Path.Combine(_root, "demo-plan.md");
        _paths = new SubtaskPaths(_root, "demo");
        _globalPath = Path.Combine(_paths.DecompositionDirectory, "plan-global.json");
        Directory.CreateDirectory(Path.Combine(_paths.DecompositionDirectory, "areas"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Check_CompleteCandidateWithBlankGapAndOverlap_ReportsNothing()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"), ("ST-002-b", "6-10"), ("ST-003-c", "9-10"));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Empty(problems);
    }

    [Fact]
    public void Check_MissingLeaf_ReportsTheUncoveredLines()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("Planzeilen 6-10", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_CorrectionDroppedAnInterval_ReportsTheGap()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"), ("ST-002-b", "8-10"));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("Planzeilen 6-7", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_UncoveredRunAcrossABlankLine_IsReportedAsOneRun()
    {
        // Arrange
        Arrange(("ST-001-a", "7-10"));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("Planzeilen 3-6", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_MoreThanTenUncoveredRuns_ReportsTenAndACount()
    {
        // Arrange
        var entries = Enumerable.Range(0, 13)
            .Select(i => (Title: $"ST-{i:000}", Lines: $"{(2 * i) + 1}-{(2 * i) + 1}"))
            .ToArray();
        Arrange(entries);
        File.WriteAllText(_globalPath, """{ "planLines": [] }""", Utf8);
        File.WriteAllText(_planPath, string.Concat(Enumerable.Repeat("Text\r\n", 25)), Utf8);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Equal(11, problems.Count);
        Assert.Contains("2 weitere", problems[10], StringComparison.Ordinal);
    }

    [Fact]
    public void Check_ForwardDependency_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"), ("ST-002-b", "6-10"));
        WriteCandidate("""[ { "title": "ST-001-a", "dependsOn": [ "ST-002-b" ] }, "ST-002-b" ]""");

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("'ST-002-b'", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_EarlierDependency_ReportsNothing()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"), ("ST-002-b", "6-10"));
        WriteCandidate("""[ "ST-001-a", { "title": "ST-002-b", "dependsOn": [ "ST-001-a" ] } ]""");

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Empty(problems);
    }

    [Fact]
    public void Check_ManifestTitleMissingFromCandidate_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-4"), ("ST-002-b", "6-10"));
        WriteCandidate("""[ "ST-001-a" ]""");

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("ST-002-b", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_CandidateTitleMissingFromManifests_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"), ("ST-002-b", "6-10"));
        WriteEntries(("ST-001-a", "3-10"));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("ST-002-b", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_DuplicateTitleIgnoringCase_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        WriteCandidate("""[ "ST-001-a", "st-001-A" ]""");

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("st-001-A", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_InvalidTitle_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        WriteCandidate("""[ "ST-001-a", "a/b" ]""");

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains(problems, p => p.Contains("'a/b'", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_MissingPlanGlobal_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "1-10"));
        File.Delete(_globalPath);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("plan-global.json", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("3-11")]
    [InlineData("0-10")]
    [InlineData("10-3")]
    [InlineData("3")]
    [InlineData(" 3-10")]
    public void Check_RangeBeyondThePlan_IsReported(string range)
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"), ("ST-002-b", range));

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains($"'{range}'", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_EmptySubtaskMd_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        File.WriteAllText(_paths.SubtaskMarkdown("ST-001-a"), string.Empty, Utf8);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("ST-001-a", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("kein JSON")]
    [InlineData("[]")]
    [InlineData("""{ "version": 1, "subtasks": [ "ST-001-a" ] }""")]
    [InlineData("""{ "version": 2, "subtasks": [] }""")]
    [InlineData("""{ "version": 2, "subtasks": [ 5 ] }""")]
    [InlineData("""{ "version": 2, "subtasks": [ { "title": "ST-001-a", "dependsOn": "x" } ] }""")]
    [InlineData("""{ "version": 2, "subtasks": [ "\ud800" ] }""")]
    public void Check_UnreadableCandidate_ReportsOneProblem(string candidate)
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        File.WriteAllText(_paths.DecompositionCandidateFile, candidate, Utf8);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("result.candidate.json", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_BrokenManifest_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        File.WriteAllText(Path.Combine(_paths.DecompositionDirectory, "areas", "2.batch-1.json"), "{", Utf8);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("2.batch-1.json", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_UnreadablePropertyNames_AreSkipped()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        File.WriteAllText(
            _paths.DecompositionCandidateFile,
            """{ "\ud800": 1, "version": 2, "subtasks": [ { "\ud800": 1, "title": "ST-001-a" } ] }""",
            Utf8);
        File.WriteAllText(
            Path.Combine(_paths.DecompositionDirectory, "areas", "1.batch-1.json"),
            """{ "\ud800": 1, "subtasks": [ { "\ud800": 1, "title": "ST-001-a", "planLines": "3-10" } ] }""",
            Utf8);
        File.WriteAllText(_globalPath, """{ "\ud800": 1, "planLines": [ "1-2" ] }""", Utf8);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Empty(problems);
    }

    [Fact]
    public void Check_MissingPlan_IsReported()
    {
        // Arrange
        Arrange(("ST-001-a", "3-10"));
        File.Delete(_planPath);

        // Act
        var problems = DecompositionGate.Check(_paths, _planPath);

        // Assert
        Assert.Contains("demo-plan.md", Assert.Single(problems), StringComparison.Ordinal);
    }

    private void Arrange(params (string Title, string Lines)[] entries)
    {
        var lines = Enumerable.Range(1, 10).Select(n => n == 5 ? "   " : $"Zeile {n}");
        File.WriteAllLines(_planPath, lines, Utf8);
        File.WriteAllText(_globalPath, """{ "planLines": [ "1-2" ] }""", Utf8);
        WriteEntries(entries);

        foreach (var (title, _) in entries)
        {
            Directory.CreateDirectory(_paths.SubtaskDirectory(title));
            File.WriteAllText(_paths.SubtaskMarkdown(title), "Beschreibung", Utf8);
        }

        WriteCandidate(JsonSerializer.Serialize(entries.Select(e => e.Title)));
    }

    private void WriteEntries(params (string Title, string Lines)[] entries)
    {
        var items = JsonSerializer.Serialize(entries.Select(e => new { title = e.Title, planLines = e.Lines }));
        File.WriteAllText(
            Path.Combine(_paths.DecompositionDirectory, "areas", "1.batch-1.json"),
            $$"""{ "area": "1", "batch": 1, "subtasks": {{items}} }""",
            Utf8);
    }

    private void WriteCandidate(string subtasks) =>
        File.WriteAllText(_paths.DecompositionCandidateFile, $$"""{ "version": 2, "subtasks": {{subtasks}} }""", Utf8);
}