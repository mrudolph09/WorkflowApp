using Workflow.Models;

namespace Workflow.Services;

/// <summary>
/// Maps every prompt file the <c>Prompt\**\*.md</c> content glob ships to the token set that
/// <em>that</em> file may use.
/// </summary>
/// <remarks>
/// <para>
/// Requirement 6.3 and 6.4: startup validation checks each template against its own set. A union
/// of all known names must never replace the per-file check - it would accept an execution-only
/// token such as <c>{subtask}</c> inside a phase prompt, which is precisely the defect the
/// per-file catalog exists to catch. <see cref="PromptVariables"/> therefore deliberately exposes
/// no union property.
/// </para>
/// <para>
/// The catalog is defined over the <em>shipped</em> set, not over <see cref="PhaseCatalog"/> alone:
/// a six-entry catalog would leave <c>counter_prompt.md</c> and <c>evidence_gate.md</c>
/// permanently unvalidated. Both are presently unreferenced by code but are shipped by the glob,
/// and both use <c>{tasktitel}</c> - a decomposition-set token. They are mapped to
/// <see cref="PromptVariables.SubtaskCreationNames"/>, the narrowest layer that admits that token;
/// widening the base set to accommodate them would silently legalise <c>{tasktitel}</c> in the
/// phase prompts as well.
/// </para>
/// <para>
/// The phase entries are derived from <see cref="PhaseCatalog.All"/> rather than repeated, so
/// a newly added phase cannot ship an uncatalogued prompt file. The five Challenge phases get
/// <see cref="PromptVariables.ChallengeNames"/>, every other phase <see cref="PromptVariables.KnownNames"/>.
/// </para>
/// </remarks>
public static class PromptTemplateCatalog
{
    /// <summary>File name inside the prompt directory to the tokens that file may use.</summary>
    /// <remarks>
    /// Keyed case-insensitively because the prompt directory lives on a Windows file system, where
    /// <c>Run_Subtask.md</c> and <c>run_subtask.md</c> are the same file.
    /// </remarks>
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> AllowedTokens { get; } =
        Build();

    private static Dictionary<string, IReadOnlyCollection<string>> Build()
    {
        var catalog = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var definition in PhaseCatalog.All)
        {
            catalog[definition.PromptFile] = PhasePipeline.IsChallengePhase(definition.Phase)
                ? PromptVariables.ChallengeNames
                : PromptVariables.KnownNames;
        }

        catalog["create_subtasks.md"] = PromptVariables.SubtaskCreationNames;
        catalog["create_subtasks_area.md"] = PromptVariables.SubtaskCreationNames;
        catalog["counter_prompt.md"] = PromptVariables.SubtaskCreationNames;
        catalog["evidence_gate.md"] = PromptVariables.SubtaskCreationNames;
        catalog["run_subtask.md"] = PromptVariables.SubtaskRunNames;

        // The decision pre-flight renders with the decomposition dictionary, so it gets that set.
        catalog["create_decisions.md"] = PromptVariables.SubtaskCreationNames;
        catalog["create_decisions_area.md"] = PromptVariables.SubtaskCreationNames;

        // Appended to the unattended sessions' system prompt by the CLI itself, never rendered: a
        // token in it would reach the agent unreplaced, so the set is empty rather than absent.
        catalog["no_human.md"] = new HashSet<string>(StringComparer.Ordinal);

        return catalog;
    }
}
