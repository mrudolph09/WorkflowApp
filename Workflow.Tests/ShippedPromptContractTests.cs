using System.IO;
using System.Text.RegularExpressions;
using Workflow.Models;
using Workflow.Services;

namespace Workflow.Tests;

/// <summary>
/// Pins the file protocol the shipped subtask prompts must state, against the very files the build
/// copies next to the application (tasks 3.2 and 3.3, requirements 6.2, 6.4, 6.6, 6.7 and 6.8).
/// </summary>
/// <remarks>
/// <para>
/// These tests read <c>Prompt\*.md</c> from the test output directory rather than a fixture, because
/// the defect they guard against is a shipped file disagreeing with <see cref="PromptVariables"/> and
/// <see cref="SubtaskPaths"/>. A fixture would agree with itself and prove nothing.
/// </para>
/// <para>
/// Separator-insensitive assertions compare against a copy in which every <c>\</c> has become
/// <c>/</c>. Both separators reach the same file on Windows, so a prompt's choice between them is
/// style, not contract; pinning one would make an editorial change fail a protocol test.
/// </para>
/// </remarks>
public sealed class ShippedPromptContractTests
{
    private const string CreateSubtasks = "create_subtasks.md";
    private const string CreateSubtasksArea = "create_subtasks_area.md";
    private const string RunSubtask = "run_subtask.md";
    private const string Simplifier = "simplifier_prompt.md";

    /// <summary>
    /// The token pattern of <see cref="PromptTemplateService"/>, restated here on purpose: a test that
    /// borrowed the production regex could not notice the production regex changing.
    /// </summary>
    private const string TokenPattern = @"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)\}";

    // The same asymmetric fixture PromptVariablesTests uses: two different roots at two different
    // depths, and a task name that matches no folder in either, so a prompt that composes the wrong
    // root cannot render correctly by coincidence.
    private const string WorkingDirectory = @"C:\src\app";
    private const string TrackingRoot = @"D:\tracking\workflows\repo";
    private const string TaskName = "alpha-task";
    private const string TaskDescription = "Erste Zeile\nZweite Zeile";

    // Execution adds two more dimensions, kept distinct from every value above and from each other so
    // a prompt that substituted the wrong one would render visibly wrong rather than plausibly right.
    private const string SubtaskTitle = "ST-042-flag-order";
    private const string SubtaskBody = "Koerper der Subtask-Beschreibung";

    private static string ShippedPromptDirectory => Path.Combine(AppContext.BaseDirectory, "Prompt");

    private static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(ShippedPromptDirectory, fileName));

    private static string ReadWithForwardSlashes(string fileName) =>
        Read(fileName).Replace('\\', '/');

    /// <summary>
    /// The file with every whitespace run collapsed to one space, so a clause asserted here survives
    /// the prompt being re-wrapped at a different column.
    /// </summary>
    private static string ReadFlattened(string fileName) =>
        Regex.Replace(Read(fileName), @"\s+", " ", RegexOptions.CultureInvariant);

    private static List<string> TokensIn(string fileName) =>
        Regex
            .Matches(Read(fileName), TokenPattern, RegexOptions.CultureInvariant)
            .Select(m => m.Groups["name"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private static string RenderCreateSubtasks() =>
        new PromptTemplateService(ShippedPromptDirectory).Render(
            CreateSubtasks,
            PromptVariables.ForSubtaskCreation(
                new TaskPaths(WorkingDirectory, TaskName),
                TaskDescription,
                new SubtaskPaths(TrackingRoot, TaskName)));

    private static string RenderCreateSubtasksArea() =>
        new PromptTemplateService(ShippedPromptDirectory).Render(
            CreateSubtasksArea,
            PromptVariables.ForSubtaskCreation(
                new TaskPaths(WorkingDirectory, TaskName),
                TaskDescription,
                new SubtaskPaths(TrackingRoot, TaskName)));

    private static string RenderRunSubtask() =>
        new PromptTemplateService(ShippedPromptDirectory).Render(
            RunSubtask,
            PromptVariables.ForSubtaskRun(
                new TaskPaths(WorkingDirectory, TaskName),
                TaskDescription,
                new SubtaskPaths(TrackingRoot, TaskName),
                SubtaskTitle,
                SubtaskBody));

    [Fact]
    public void CreateSubtasksPrompt_RendersWithoutAnUnknownPlaceholder()
    {
        // Render throws PromptTemplateException on the first token no substitution set covers, which
        // is what the shipped file did with {task_path} and {subtask_title}.
        var rendered = RenderCreateSubtasks();

        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task", rendered, StringComparison.Ordinal);
        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task\subtasks", rendered, StringComparison.Ordinal);
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
    }

    [Fact]
    public void CreateSubtasksPrompt_UsesOnlyTokensOfTheDecompositionSet()
    {
        var unsupported = TokensIn(CreateSubtasks)
            .Where(t => !PromptVariables.SubtaskCreationNames.Contains(t))
            .ToList();

        Assert.Empty(unsupported);
    }

    [Fact]
    public void SubtaskAreaRules_LeavesTheSubtaskTitleToTheAgent()
    {
        // The title is a name the session invents once per subtask. As a brace token the application
        // would substitute one value for all of them and destroy the instruction; the angle-bracket
        // form is invisible to the token regex.
        Assert.DoesNotContain("subtask_title", TokensIn(CreateSubtasksArea), StringComparer.Ordinal);
        Assert.Contains("<subtask_title>", Read(CreateSubtasksArea), StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_NamesTheTaskFolderAsTheIndexLocation()
    {
        var text = ReadWithForwardSlashes(CreateSubtasks);

        Assert.Contains("{task_path}/result.json", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/result.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_DoesNotDeriveThePathsTheApplicationSupplies()
    {
        var text = ReadWithForwardSlashes(CreateSubtasks);

        // Both tokens are absolute (requirement 6.6), so prefixing either with the tracking root -
        // the defect in the source text - yields a doubled path.
        Assert.DoesNotContain("{workflow_path}/{tasktitel}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/{task_path}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/{subtask_path}", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_UsesTheSingularFlagName()
    {
        var text = Read(CreateSubtasks);

        Assert.DoesNotContain("results.json", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("result.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_RequiresANonEmptyOrderedIndex()
    {
        var text = Read(CreateSubtasksArea);

        // A zero-byte file never satisfies the application's non-empty-file rule.
        Assert.Contains("darf nicht leer sein", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"subtasks\"", text, StringComparison.Ordinal);
        Assert.Contains("Ausführungsreihenfolge", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_ShowsPendingAsTheInitialStatus()
    {
        var text = Read(CreateSubtasksArea);

        Assert.Contains("\"status\": \"pending\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"status\": \"complete\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_RequiresAtomicPublicationOfBothFiles()
    {
        var text = Read(CreateSubtasksArea);

        Assert.Contains("status.json.tmp", text, StringComparison.Ordinal);
        Assert.Contains("result.candidate.json.tmp", text, StringComparison.Ordinal);
        Assert.Contains("umbenennen", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubtaskAreaRules_ExplainsWhatMakesASubtaskTitleUnsafe()
    {
        var text = Read(CreateSubtasksArea);

        // The rules the application enforces in SubtaskPaths.IsValidTitle, stated where the titles
        // are invented rather than discovered when the index is rejected.
        Assert.Contains("Ordnername", text, StringComparison.Ordinal);
        Assert.Contains("`\\`", text, StringComparison.Ordinal);
        Assert.Contains("`/`", text, StringComparison.Ordinal);
        Assert.Contains("`:`", text, StringComparison.Ordinal);
        Assert.Contains("`..`", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_TitlesTheApplicationRejectsAreTheOnesItCallsUnsafe()
    {
        // Pins the explanation to the rule rather than to its wording: every character the prompt
        // forbids really is rejected, so the two cannot drift apart.
        Assert.False(SubtaskPaths.IsValidTitle(@"ST-001\nested"));
        Assert.False(SubtaskPaths.IsValidTitle("ST-001/nested"));
        Assert.False(SubtaskPaths.IsValidTitle("C:ST-001"));
        Assert.False(SubtaskPaths.IsValidTitle(".."));
        Assert.True(SubtaskPaths.IsValidTitle("ST-001-kurzer-titel"));
    }

    [Fact]
    public void RunSubtaskPrompt_RendersWithoutAnUnknownPlaceholder()
    {
        var rendered = RenderRunSubtask();

        // The substituted values carry Windows separators while the prompt writes its own with '/',
        // so the composed paths are compared in the same separator-insensitive form as the sources.
        var slashed = rendered.Replace('\\', '/');

        Assert.Contains(SubtaskBody, rendered, StringComparison.Ordinal);
        Assert.Contains(
            "D:/tracking/workflows/repo/alpha-task/subtasks/ST-042-flag-order",
            slashed,
            StringComparison.Ordinal);

        // The doubled prefix the source text produced: an absolute token pasted behind another root.
        Assert.DoesNotContain(
            "D:/tracking/workflows/repo/D:/tracking/workflows/repo",
            slashed,
            StringComparison.Ordinal);
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
    }

    [Fact]
    public void RunSubtaskPrompt_UsesOnlyTokensOfTheExecutionSet()
    {
        var unsupported = TokensIn(RunSubtask)
            .Where(t => !PromptVariables.SubtaskRunNames.Contains(t))
            .ToList();

        Assert.Empty(unsupported);
    }

    [Fact]
    public void RunSubtaskPrompt_LetsTheApplicationSubstituteTheSubtaskTitle()
    {
        // The inverse of SubtaskAreaRules_LeavesTheSubtaskTitleToTheAgent: at execution time the
        // application is running one known subtask and holds its title, so re-deriving it in angle
        // form would hand the session a name it cannot resolve (requirements 6.4 and 6.6).
        Assert.Contains("subtask_title", TokensIn(RunSubtask), StringComparer.Ordinal);
        Assert.DoesNotContain("<subtask_title>", Read(RunSubtask), StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_DoesNotDeriveThePathsTheApplicationSupplies()
    {
        var text = ReadWithForwardSlashes(RunSubtask);

        Assert.DoesNotContain("{workflow_path}/{subtask_path}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/{task_path}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{task_path}/subtasks", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_NamesTheTaskFolderForGlobalFindings()
    {
        var text = ReadWithForwardSlashes(RunSubtask);

        // Requirement 6.8: task-wide findings live beside the per-subtask ones, at the task root, so
        // that {subtask_path} holds nothing but subtask folders.
        Assert.Contains("{task_path}/findings.md", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{subtask_path}/findings.md", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_NamesBothCompletionFilesInTheSubtaskFolder()
    {
        var text = ReadWithForwardSlashes(RunSubtask);

        Assert.Contains("{subtask_path}/{subtask_title}/status.json", text, StringComparison.Ordinal);
        Assert.Contains("{subtask_path}/{subtask_title}/result.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_UsesTheSingularFlagName()
    {
        var text = Read(RunSubtask);

        Assert.DoesNotContain("results.json", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("result.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_RequiresANonEmptyFlag()
    {
        var text = Read(RunSubtask);

        // A zero-byte file reads as no flag at all, so the session would appear never to have finished.
        Assert.Contains("must not be empty", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("0 byte", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RunSubtaskPrompt_RequiresAtomicPublicationOfBothFiles()
    {
        var text = Read(RunSubtask);

        Assert.Contains("status.json.tmp", text, StringComparison.Ordinal);
        Assert.Contains("result.json.tmp", text, StringComparison.Ordinal);
        Assert.Contains("rename", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RunSubtaskPrompt_PublishesTheStatusPayloadBeforeTheFlag()
    {
        var text = Read(RunSubtask);

        // Structural, not editorial: whatever the wording, the temporary file of the payload must be
        // introduced before the temporary file of the flag the application actually watches (6.2).
        var status = text.IndexOf("status.json.tmp", StringComparison.Ordinal);
        var flag = text.IndexOf("result.json.tmp", StringComparison.Ordinal);

        Assert.InRange(status, 0, int.MaxValue);
        Assert.InRange(flag, status + 1, int.MaxValue);
    }

    [Fact]
    public void RunSubtaskPrompt_StatesThePublicationOrderBeforeItDescribesEitherFile()
    {
        var text = Read(RunSubtask);

        // The sibling test above compares the two *.tmp names, which the prompt happens to list in one
        // single sentence of the atomic-publication section; that pins word order inside a list, not
        // the protocol. Requirement 6.2 is about which file reaches the disk first, so this compares
        // the bare names: their first mention is the explicit order statement, and inverting it - the
        // exact defect the application cannot survive, because it watches the flag and reads the
        // payload only afterwards - moves the flag in front of the payload here.
        var status = text.IndexOf("status.json", StringComparison.Ordinal);
        var flag = text.IndexOf("result.json", StringComparison.Ordinal);

        Assert.InRange(status, 0, int.MaxValue);
        Assert.InRange(flag, status + 1, int.MaxValue);
    }

    [Fact]
    public void RunSubtaskPrompt_StatesTheOutcomeFieldsTheApplicationReads()
    {
        var text = Read(RunSubtask);

        Assert.Contains("\"status\": \"complete\"", text, StringComparison.Ordinal);
        Assert.Contains("failreason", text, StringComparison.Ordinal);
        Assert.Contains("\"failed\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_DoesNotAskForAnOrderedIndexInTheFlag()
    {
        var text = Read(RunSubtask);

        // The ordered index is the creation prompt's task-level result.json (requirement 6.7). The
        // per-subtask flag is only a flag; the application never interprets its contents.
        Assert.DoesNotContain("right order", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"subtasks\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_KeepsTheAcceptanceGate()
    {
        // Design P12: correcting the file protocol must not cost the verification gate.
        Assert.Contains("verify.ps1", Read(RunSubtask), StringComparison.Ordinal);
    }

    // --- Gate results and open items: a gate step that cannot run here no longer holds back the
    // done file or "complete", while a red one still does and is never relabelled. ---------------

    private const string Implementation = "implementation_prompt.md";

    [Theory]
    [InlineData(Implementation)]
    [InlineData(RunSubtask)]
    public void GatePrompts_ShippedFile_StateTheStepResultsAndTheClosedListOfReasons(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var section = text.IndexOf("## Gate results and open items", StringComparison.Ordinal);

        // Assert
        Assert.InRange(section, 0, int.MaxValue);
        Assert.Contains("`passed`", text, StringComparison.Ordinal);
        Assert.Contains("`failed`", text, StringComparison.Ordinal);
        Assert.Contains("`not_run`", text, StringComparison.Ordinal);
        Assert.Contains("this list is exhaustive", text, StringComparison.Ordinal);
        Assert.Contains("the gate itself lists the step as manual or as a human checkpoint", text, StringComparison.Ordinal);
        Assert.Contains("the step needs the interactive desktop or UI interaction", text, StringComparison.Ordinal);
        Assert.Contains("required hardware, an external system or an approval is not available", text, StringComparison.Ordinal);
        Assert.Contains("the named gate script does not exist in the target repository", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Implementation)]
    [InlineData(RunSubtask)]
    public void GatePrompts_ShippedFile_LetAFailedStepBlockAndNeverRelabelIt(string fileName)
    {
        // Arrange
        var text = ReadFlattened(fileName);

        // Act
        var blocks = text.Contains("A `failed` step blocks completion", StringComparison.Ordinal);

        // Assert
        Assert.True(blocks);
        Assert.Contains("it is never relabelled `not_run`", text, StringComparison.Ordinal);
        Assert.Contains("A `not_run` step does not block completion", text, StringComparison.Ordinal);
        Assert.Contains("every skipped check is `not_run` and an open item", text, StringComparison.Ordinal);
        Assert.DoesNotContain("`Workflow\\verify.ps1` exits 0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ImplementationPrompt_ShippedFile_PrescribesTheDoneFileSectionsTheApplicationReads()
    {
        // Arrange
        var text = Read(Implementation);

        // Act
        var heading = text.IndexOf("## Offene Punkte", StringComparison.Ordinal);

        // Assert
        Assert.InRange(heading, 0, int.MaxValue);
        Assert.Contains("{done_path}", text, StringComparison.Ordinal);
        Assert.Contains("## Gate-Ergebnis", text, StringComparison.Ordinal);
        Assert.Contains("`- keine`", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RunSubtaskPrompt_ShippedFile_AddsTheOpenGateItemsArrayToTheStatusPayload()
    {
        // Arrange
        var text = Read(RunSubtask);

        // Act
        var example = text.IndexOf("\"openGateItems\": []", StringComparison.Ordinal);

        // Assert
        Assert.InRange(example, 0, int.MaxValue);
        Assert.Contains("`status`, `failreason` and `openGateItems`", text, StringComparison.Ordinal);
        Assert.Contains("A subtask with open items is still `complete`", ReadFlattened(RunSubtask), StringComparison.Ordinal);
    }

    // --- Unattended runs (B6-B8) ---------------------------------------------------------------

    private const string CreateDecisions = "create_decisions.md";
    private const string CreateDecisionsArea = "create_decisions_area.md";
    private const string NoHuman = "no_human.md";

    [Fact]
    public void CreateDecisionsPrompt_RendersWithTheDecompositionSet()
    {
        var rendered = new PromptTemplateService(ShippedPromptDirectory).Render(
            CreateDecisions,
            PromptVariables.ForSubtaskCreation(
                new TaskPaths(WorkingDirectory, TaskName),
                TaskDescription,
                new SubtaskPaths(TrackingRoot, TaskName)));

        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task/decisions.md", rendered, StringComparison.Ordinal);
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
    }

    [Fact]
    public void DecisionRules_RendersWithTheDecompositionSet()
    {
        // Arrange
        var service = new PromptTemplateService(ShippedPromptDirectory);
        var variables = PromptVariables.ForSubtaskCreation(
            new TaskPaths(WorkingDirectory, TaskName),
            TaskDescription,
            new SubtaskPaths(TrackingRoot, TaskName));

        // Act
        var rendered = service.Render(CreateDecisionsArea, variables);

        // Assert
        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task/decisions.md", rendered, StringComparison.Ordinal);
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
    }

    /// <summary>The pre-flight's subagent rules carry the log format.</summary>
    [Fact]
    public void DecisionRules_DescribesTheLogFormat()
    {
        // Arrange
        const string log = "{task_path}/decisions.md";

        // Act
        var text = Read(CreateDecisionsArea);
        var flattened = ReadFlattened(CreateDecisionsArea);

        // Assert
        Assert.Contains(log, text, StringComparison.Ordinal);
        Assert.Contains("- decision:", text, StringComparison.Ordinal);
        Assert.Contains("- rationale:", text, StringComparison.Ordinal);
        Assert.Contains("A-NNN", text, StringComparison.Ordinal);
        Assert.Contains("alten Format", flattened, StringComparison.Ordinal);
        Assert.Contains("Sammeleintrag", flattened, StringComparison.Ordinal);
        Assert.Contains("behalte seine `A-NNN`-Einträge", flattened, StringComparison.Ordinal);
    }

    /// <summary>The coordinator ends the pre-flight session with the done marker.</summary>
    [Fact]
    public void CreateDecisionsPrompt_WritesTheDoneMarkerLast()
    {
        // Arrange
        const string log = "{task_path}/decisions.md";
        const string marker = "{task_path}/decisions.done";

        // Act
        var text = Read(CreateDecisions);

        // Assert
        Assert.Contains(marker, text, StringComparison.Ordinal);
        Assert.True(
            text.IndexOf(marker, StringComparison.Ordinal) > text.LastIndexOf(log, StringComparison.Ordinal),
            "The done marker must be named after the last mention of the decisions log.");
    }

    /// <summary>A subagent told to write a marker would end the pre-flight early.</summary>
    [Fact]
    public void DecisionRules_NeverWritesTheMarkers()
    {
        // Arrange
        const string rule = "Du schreibst nie {task_path}/decisions.done und nie {task_path}/decisions.continue";

        // Act
        var flattened = ReadFlattened(CreateDecisionsArea);

        // Assert
        Assert.Contains(rule, flattened, StringComparison.Ordinal);
        Assert.DoesNotContain("Schreibe zuletzt", flattened, StringComparison.Ordinal);
    }

    /// <summary>Workers read only parts of the log, so an atomic rewrite must carry the rest over.</summary>
    [Fact]
    public void DecisionRules_KeepsUnreadEntriesWhenWritingAtomically()
    {
        // Arrange
        const string rule = "Einträge, die du nicht gelesen hast, bleiben unverändert erhalten";

        // Act
        var flattened = ReadFlattened(CreateDecisionsArea);

        // Assert
        Assert.Contains(rule, flattened, StringComparison.Ordinal);
    }

    [Fact]
    public void DecisionRules_UsesOnlyTokensOfTheDecompositionSet()
    {
        // Arrange
        var tokens = TokensIn(CreateDecisionsArea);

        // Act
        var unsupported = tokens.Where(t => !PromptVariables.SubtaskCreationNames.Contains(t)).ToList();

        // Assert
        Assert.Empty(unsupported);
    }

    [Fact]
    public void CreateDecisionsPrompt_UsesOnlyTokensOfTheDecompositionSet()
    {
        // Arrange
        var tokens = TokensIn(CreateDecisions);

        // Act
        var unsupported = tokens.Where(t => !PromptVariables.SubtaskCreationNames.Contains(t)).ToList();

        // Assert
        Assert.Empty(unsupported);
    }

    [Fact]
    public void CreateDecisionsPrompt_DelegatesScanningToBatchSubagents()
    {
        // Arrange
        const string rules = "{decomposition_path}/create_decisions_area.md";

        // Act
        var flattened = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains(rules, flattened, StringComparison.Ordinal);
        Assert.Contains("höchstens 20 KB", flattened, StringComparison.Ordinal);
        Assert.Contains("Abschluss", flattened, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_KeepsTheCoordinatorAwayFromTheSubtasks()
    {
        // Arrange
        const string rule = "Du liest selbst keine subtask.md";

        // Act
        var text = Read(CreateDecisions);

        // Assert
        Assert.Contains(rule, text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_StartsEverySubagentWithLowEffort()
    {
        // Arrange
        const string dispatch = "Typ `general-purpose`, Parameter `effort` = `low`";

        // Act
        var flattened = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains(dispatch, flattened, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_HandsOverAfterThirtyCalls()
    {
        // Arrange
        const string limit = "höchstens 30 Subagent-Aufrufe";

        // Act
        var flattened = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains(limit, flattened, StringComparison.Ordinal);
        Assert.Contains("{decomposition_path}/checkpoint-decisions.md", flattened, StringComparison.Ordinal);
        Assert.Contains("{task_path}/decisions.continue", flattened, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_IgnoresTheStallMessageAfterAnAbort()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains("Hast du die Vorab-Session abgebrochen (`## Vorab-Session abgebrochen` geschrieben), gilt diese Nachricht nicht: schreibe weder Checkpoint noch `{task_path}/decisions.continue`.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_CheckpointsTheNextOpenStep()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains("den nächsten offenen Schritt, zum Beispiel eine ausstehende Wiederholung", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateDecisionsPrompt_WritesTheMarkerOnlyAfterBothFinished()
    {
        // Arrange
        const string rule = "nur, wenn ein Prüfer-Batch und die letzte Abschluss-Seite `fertig` gemeldet haben";

        // Act
        var flattened = ReadFlattened(CreateDecisions);

        // Assert
        Assert.Contains(rule, flattened, StringComparison.Ordinal);
    }

    /// <summary>The no-human appendix points at the decisions log and states the hard-boundary rule.</summary>
    [Fact]
    public void NoHumanPrompt_IsPlainTextThatPointsAtTheDecisions()
    {
        // Arrange
        var flattened = ReadFlattened(NoHuman);

        // Act
        var tokens = TokensIn(NoHuman);

        // Assert
        // Appended verbatim by the CLI, never rendered: a token would reach the agent unreplaced.
        Assert.Empty(tokens);
        Assert.Contains("AskUserQuestion", flattened, StringComparison.Ordinal);
        Assert.Contains("decisions.md", flattened, StringComparison.Ordinal);
        Assert.Contains("A-NNN", flattened, StringComparison.Ordinal);
        Assert.Contains("hard boundary", flattened, StringComparison.Ordinal);
        Assert.Contains("no reason to fail", flattened, StringComparison.Ordinal);
        Assert.Contains("still fails after your fix attempts", flattened, StringComparison.Ordinal);
    }

    /// <summary>The subtask prompt states the decision rule and keeps the gate rules.</summary>
    [Fact]
    public void RunSubtaskPrompt_StatesTheDecisionRule()
    {
        // Arrange
        var flattened = ReadFlattened(RunSubtask);

        // Act
        var contains = new[]
        {
            "A-NNN",
            "{task_path}/decisions.md",
            "every option would cross a hard boundary",
            "no failure reason",
            "still red after",
            "Without a fix the subtask finishes `failed`.",
            "`policy: desktop-job` means request the step as a desktop job",
        };

        // Assert
        Assert.All(contains, phrase => Assert.Contains(phrase, flattened, StringComparison.Ordinal));
    }

    /// <summary>No shipped prompt plans or waits for a human gate.</summary>
    [Fact]
    public void ShippedPrompts_ContainNoHumanGateWording()
    {
        // Arrange
        string[] forbidden =
        [
            "you cannot do UI tests",
            "unresolved human decisions",
            "Der User prüft",
            "vom User einmal freigeben",
            "Do not guess",
            "- answer:",
            "freigeben mit Play",
            "decisions.approved.json",
        ];

        // Act
        var offences = Directory
            .EnumerateFiles(ShippedPromptDirectory, "*.md")
            .SelectMany(file => forbidden
                .Where(phrase => File.ReadAllText(file).Contains(phrase, StringComparison.Ordinal))
                .Select(phrase => $"{Path.GetFileName(file)}: {phrase}"))
            .ToList();

        // Assert
        Assert.Empty(offences);
    }

    /// <summary>The four phase prompts carry the identical autonomy paragraph.</summary>
    [Fact]
    public void PhasePrompts_ShareTheIdenticalAutonomyBlock()
    {
        // Arrange
        string[] phasePrompts = ["initial_prompt.md", "simplifier_prompt.md", "review_prompt.md", "resolve_review_prompt.md"];

        // Act
        var blocks = phasePrompts.Select(name => AutonomyBlock(Read(name))).ToList();

        // Assert
        Assert.All(blocks, block => Assert.StartsWith("Autonomous run:", block, StringComparison.Ordinal));
        Assert.All(blocks, block => Assert.Equal(blocks[0], block));
        Assert.Contains("Commits: only as far as the task description permits.", blocks[0], StringComparison.Ordinal);
    }

    /// <summary>The paragraph that starts with "Autonomous run:", up to the next blank line, newlines normalised.</summary>
    private static string AutonomyBlock(string text)
    {
        var normalised = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        var start = normalised.IndexOf("Autonomous run:", StringComparison.Ordinal);
        Assert.InRange(start, 0, int.MaxValue);
        var end = normalised.IndexOf("\n\n", start, StringComparison.Ordinal);

        return end < 0 ? normalised[start..] : normalised[start..end];
    }

    [Fact]
    public void RunSubtaskPrompt_StatesTheUnattendedRulesBeforeTheCompletionProtocol()
    {
        var text = Read(RunSubtask);

        var unattended = text.IndexOf("## Unattended run", StringComparison.Ordinal);
        var desktopJobs = text.IndexOf("## Desktop jobs", StringComparison.Ordinal);
        var signalling = text.IndexOf("## Signalling completion", StringComparison.Ordinal);

        Assert.InRange(unattended, 0, int.MaxValue);
        Assert.InRange(desktopJobs, unattended + 1, int.MaxValue);
        Assert.InRange(signalling, desktopJobs + 1, int.MaxValue);
        Assert.Contains("{task_path}/decisions.md", text, StringComparison.Ordinal);
        Assert.Contains("{subtask_path}/{subtask_title}/", text, StringComparison.Ordinal);
        Assert.Contains("\"deferred\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_PlacesTheUnattendedSectionBeforeTheSubtaskFormat()
    {
        var text = Read(CreateSubtasksArea);

        var requirements = text.IndexOf("## Anforderungen an eine Subtask", StringComparison.Ordinal);
        var unattended = text.IndexOf("## Unbeaufsichtigter Lauf", StringComparison.Ordinal);
        var format = text.IndexOf("Verwende dieses Format", StringComparison.Ordinal);

        Assert.InRange(requirements, 0, int.MaxValue);
        Assert.InRange(unattended, requirements + 1, int.MaxValue);
        Assert.InRange(format, unattended + 1, int.MaxValue);
        Assert.Contains("{task_path}/decisions.md", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_DescribesTheVersionTwoIndexWithDependencies()
    {
        var text = Read(CreateSubtasksArea);

        Assert.Contains("\"version\": 2", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"version\": 1", text, StringComparison.Ordinal);
        Assert.Contains("\"dependsOn\": [\"ST-001-erster-titel\"]", text, StringComparison.Ordinal);
        Assert.Contains("dependsOn: []", text, StringComparison.Ordinal);
    }

    // --- create_subtasks.md: the coordinator, which only starts subagents. -------------------------

    [Fact]
    public void CreateSubtasksPrompt_KeepsTheCoordinatorAwayFromTheSources()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("Du liest weder die Spezifikation noch den Plan noch eine subtask.md", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_PointsEverySubagentAtTheRenderedRules()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("{decomposition_path}/create_subtasks_area.md", text, StringComparison.Ordinal);
        Assert.Contains("{decomposition_path}/journal.md", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_StartsEverySubagentWithLowEffort()
    {
        // Arrange
        const string dispatch = "Typ `general-purpose`, Parameter `effort` = `low`";

        // Act
        var flattened = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains(dispatch, flattened, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_HandsOverAfterThirtyCalls()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("höchstens 30 Subagent-Aufrufe", text, StringComparison.Ordinal);
        Assert.Contains("{task_path}/decomposition.continue", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_NeverPublishesAPartialIndex()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("Schreibe nie {task_path}/result.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_IgnoresTheStallMessageAfterAnAbort()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("Hast du die Zerlegung abgebrochen (`## Zerlegung abgebrochen` geschrieben), gilt diese Nachricht nicht: schreibe weder Checkpoint noch `{task_path}/decomposition.continue`.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_CheckpointsTheNextOpenStep()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("den nächsten offenen Schritt (zum Beispiel `Pruefer 1.2#3` oder eine ausstehende Wiederholung)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_StartsSubagentsOneAtATime()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("immer nur einen gleichzeitig", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_ResumesFromTheCheckpointNotTheJournal()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("{decomposition_path}/checkpoint.md", text, StringComparison.Ordinal);
        Assert.Contains("Das Journal liest du nie", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_AbortsOnAFailedCorrection()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("Es gibt kein Weitermachen trotz Fehler", text, StringComparison.Ordinal);
        Assert.DoesNotContain("in jedem Fall", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateSubtasksPrompt_LeavesThePublicationToTheApplication()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasks);

        // Assert
        Assert.Contains("{task_path}/result.candidate.json", text, StringComparison.Ordinal);
        Assert.Contains("Schreibe nie {task_path}/result.json", text, StringComparison.Ordinal);
    }

    // --- create_subtasks_area.md: the rules every decomposition subagent reads. -------------------

    [Fact]
    public void SubtaskAreaRules_RendersWithoutAnUnknownPlaceholder()
    {
        // Arrange / Act
        var rendered = RenderCreateSubtasksArea();

        // Assert
        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task\decomposition", rendered, StringComparison.Ordinal);
        Assert.Contains(@"D:\tracking\workflows\repo\alpha-task\subtasks", rendered, StringComparison.Ordinal);
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
    }

    [Fact]
    public void SubtaskAreaRules_UsesOnlyTokensOfTheDecompositionSet()
    {
        // Arrange
        var tokens = TokensIn(CreateSubtasksArea);

        // Act
        var unsupported = tokens.Where(t => !PromptVariables.SubtaskCreationNames.Contains(t)).ToList();

        // Assert
        Assert.Empty(unsupported);
    }

    [Fact]
    public void SubtaskAreaRules_DoesNotDeriveThePathsTheApplicationSupplies()
    {
        // Arrange / Act
        var text = ReadWithForwardSlashes(CreateSubtasksArea);

        // Assert
        Assert.DoesNotContain("{workflow_path}/{tasktitel}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/{task_path}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("{workflow_path}/{subtask_path}", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_DefinesEveryRoleTheCoordinatorStarts()
    {
        // Arrange / Act
        var text = Read(CreateSubtasksArea);

        // Assert
        Assert.Contains("## Rolle Gliederer", text, StringComparison.Ordinal);
        Assert.Contains("## Rolle Autor", text, StringComparison.Ordinal);
        Assert.Contains("## Rolle Pruefer", text, StringComparison.Ordinal);
        Assert.Contains("## Rolle Gesamtpruefer", text, StringComparison.Ordinal);
        Assert.Contains("## Rolle Korrektor", text, StringComparison.Ordinal);
        Assert.Contains("## Rolle Indexer", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_ReservesTheIndexForTheIndexerAndTheMarkerForTheCoordinator()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasksArea);

        // Assert
        Assert.Contains("Nur der Indexer schreibt {task_path}/result.candidate.json", text, StringComparison.Ordinal);
        Assert.Contains("{task_path}/result.json schreibt nur die Anwendung", text, StringComparison.Ordinal);
        Assert.Contains("{task_path}/decomposition.continue", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_StatesTheLimits()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasksArea);

        // Assert
        Assert.Contains("64 KB", text, StringComparison.Ordinal);
        Assert.Contains("8 KB", text, StringComparison.Ordinal);
        Assert.Contains("16 KB", text, StringComparison.Ordinal);
        Assert.Contains("24 KB", text, StringComparison.Ordinal);
        Assert.Contains("4 KB `subtask.md` erreicht", text, StringComparison.Ordinal);
        Assert.Contains("300 Zeichen", text, StringComparison.Ordinal);
        Assert.Contains("an Zeilengrenzen", text, StringComparison.Ordinal);
        Assert.DoesNotContain("32 KB", text, StringComparison.Ordinal);
        Assert.DoesNotContain("120 KB", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_StaysWithinItsOwnBudget()
    {
        // Arrange
        var file = new FileInfo(Path.Combine(ShippedPromptDirectory, CreateSubtasksArea));

        // Act
        var length = file.Length;

        // Assert - every subagent reads this file in full, so it counts against each one's budget.
        Assert.InRange(length, 1, 24 * 1024);
    }

    [Fact]
    public void SubtaskAreaRules_IndexerBuildsTheCandidateByScript()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasksArea);

        // Assert
        Assert.Contains("per PowerShell-Skript", text, StringComparison.Ordinal);
        Assert.Contains("{decomposition_path}/plan-global.json", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SubtaskAreaRules_EndsEveryRoleWithOneJournalLine()
    {
        // Arrange / Act
        var text = ReadFlattened(CreateSubtasksArea);

        // Assert
        Assert.Contains("{decomposition_path}/journal.md", text, StringComparison.Ordinal);
        Assert.Contains("genau eine Zeile", text, StringComparison.Ordinal);
    }

    // --- simplifier_prompt.md: the Vereinfachen phase between Spezifikation and Review. ---------

    [Fact]
    public void SimplifierPrompt_ShippedFile_NamesSpecPlanTaskAndReportTokens()
    {
        // Arrange
        var tokens = TokensIn(Simplifier);

        // Act
        var missing = new[] { "spec_path", "plan_path", "taskbeschreibung", "simplified_path" }
            .Where(t => !tokens.Contains(t, StringComparer.Ordinal))
            .ToList();

        // Assert
        Assert.Empty(missing);
    }

    [Fact]
    public void SimplifierPrompt_ShippedFile_UsesOnlyTokensOfTheBaseSet()
    {
        // Arrange
        var tokens = TokensIn(Simplifier);

        // Act
        var unsupported = tokens.Where(t => !PromptVariables.KnownNames.Contains(t)).ToList();

        // Assert
        Assert.Empty(unsupported);
    }

    [Fact]
    public void SimplifierPrompt_ShippedFile_WritesTheReportAsTheVeryLastAction()
    {
        // Arrange
        var text = ReadFlattened(Simplifier);

        // Act
        var finish = text.IndexOf("## Finish", StringComparison.Ordinal);

        // Assert - the report is the phase's completion marker, so writing it early ends the session
        // while the spec and plan are still being edited.
        Assert.InRange(finish, 0, int.MaxValue);
        Assert.Contains(
            "write the simplification report to {simplified_path} as the very last action of this session",
            text,
            StringComparison.Ordinal);
        Assert.Contains("never write it before your edits are finished", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SimplifierPrompt_ShippedFile_ForbidsImplementingAndTouchingOtherFiles()
    {
        // Arrange
        var text = ReadFlattened(Simplifier);

        // Act
        var editsInPlace = text.Contains("Edit both files in place.", StringComparison.Ordinal);

        // Assert
        Assert.True(editsInPlace);
        Assert.Contains("Do not implement anything.", text, StringComparison.Ordinal);
        Assert.Contains(
            "Do not create or change any file other than the specification, the plan and the simplification report.",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SimplifierPrompt_ShippedFile_ForbidsDroppingARequirementOfTheOriginalTask()
    {
        // Arrange
        var text = ReadFlattened(Simplifier);

        // Act
        var guardrails = text.IndexOf("## Guardrails", StringComparison.Ordinal);

        // Assert
        Assert.InRange(guardrails, 0, int.MaxValue);
        Assert.Contains("Never drop a requirement of the original task", text, StringComparison.Ordinal);
        Assert.Contains("A simpler plan that does not solve the task is a failure.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SimplifierPrompt_RenderedWithTheBaseSet_LeavesNoPlaceholder()
    {
        // Arrange
        var service = new PromptTemplateService(ShippedPromptDirectory);
        var variables = PromptVariables.For(new TaskPaths(WorkingDirectory, TaskName), TaskDescription);

        // Act
        var rendered = service.Render(Simplifier, variables);

        // Assert
        Assert.Empty(Regex.Matches(rendered, TokenPattern, RegexOptions.CultureInvariant));
        Assert.Contains("./alpha-task/alpha-task-simplified.md", rendered, StringComparison.Ordinal);
    }
}