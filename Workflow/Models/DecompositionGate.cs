using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Workflow.Models;

/// <summary>
/// Mechanical check of the agent-written index candidate against the plan, run before the application publishes
/// the candidate as <c>result.json</c>. It only reads files.
/// </summary>
/// <remarks>
/// Every non-blank plan line must lie in a range of <c>plan-global.json</c> or of a batch manifest entry.
/// Overlapping ranges are allowed.
/// </remarks>
public static class DecompositionGate
{
    /// <summary>Upper bound of the uncovered runs and missing titles that are named one by one.</summary>
    private const int MaxNamed = 10;

    /// <summary>Checks whether the index candidate may be published.</summary>
    /// <param name="tracking">The task's tracking paths.</param>
    /// <param name="planAbsolute">Absolute path of the plan file.</param>
    /// <returns>German problem lines; empty when the candidate may be published.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static IReadOnlyList<string> Check(SubtaskPaths tracking, string planAbsolute)
    {
        ArgumentNullException.ThrowIfNull(tracking);
        ArgumentNullException.ThrowIfNull(planAbsolute);

        var problems = new List<string>();
        var candidate = ReadCandidate(tracking.DecompositionCandidateFile, problems);
        if (candidate is null)
        {
            return problems;
        }

        var titles = CheckTitles(candidate, problems);
        CheckDependencies(candidate, problems);
        CheckFolders(tracking, titles, problems);

        var plan = ReadPlan(planAbsolute);
        var ranges = new List<(int From, int To)>();
        var manifestTitles = ReadManifests(tracking, plan?.Length, ranges, problems);
        ReadPlanGlobal(tracking, plan?.Length, ranges, problems);

        if (plan is null)
        {
            problems.Add($"Die Plandatei '{planAbsolute}' ist nicht lesbar.");
        }

        CheckTitleSets(titles, manifestTitles, problems);

        if (plan is not null)
        {
            CheckCoverage(plan, ranges, problems);
        }

        return problems;
    }

    /// <summary>Reads the candidate; null (with one problem) when it does not have the required shape.</summary>
    private static List<(string Title, List<string> DependsOn)>? ReadCandidate(string path, List<string> problems)
    {
        using var document = ReadJson(path);
        var entries = document is null ? null : ParseEntries(document.RootElement);
        if (entries is null)
        {
            problems.Add(
                "result.candidate.json ist nicht lesbar oder hat nicht die Form "
                + "{ \"version\": 2, \"subtasks\": [ ... ] } mit mindestens einem gueltigen Eintrag.");
        }

        return entries;
    }

    private static List<(string Title, List<string> DependsOn)>? ParseEntries(JsonElement root)
    {
        if (Property(root, "version") is not { ValueKind: JsonValueKind.Number } version
            || !version.TryGetInt32(out var number)
            || number != 2
            || Property(root, "subtasks") is not { ValueKind: JsonValueKind.Array } subtasks
            || subtasks.GetArrayLength() == 0)
        {
            return null;
        }

        var entries = new List<(string Title, List<string> DependsOn)>();
        foreach (var element in subtasks.EnumerateArray())
        {
            var title = Text(element.ValueKind == JsonValueKind.String ? element : Property(element, "title"));
            var dependsOn = ParseDependsOn(Property(element, "dependsOn"));
            if (title is null || dependsOn is null)
            {
                return null;
            }

            entries.Add((title, dependsOn));
        }

        return entries;
    }

    /// <summary>Empty when absent or null; null when the value is not an array of strings.</summary>
    private static List<string>? ParseDependsOn(JsonElement? value)
    {
        if (value is not { } element || element.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (element.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var names = element.EnumerateArray().Select(item => Text(item)).ToList();

        return names.Contains(null) ? null : names.OfType<string>().ToList();
    }

    /// <summary>Reports invalid and duplicate titles.</summary>
    /// <returns>The distinct titles in candidate order.</returns>
    private static List<string> CheckTitles(
        List<(string Title, List<string> DependsOn)> candidate,
        List<string> problems)
    {
        var titles = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (title, _) in candidate)
        {
            if (!SubtaskPaths.IsValidTitle(title))
            {
                problems.Add($"Ungueltiger Subtask-Name: '{title}'.");
            }

            if (seen.Add(title))
            {
                titles.Add(title);
            }
            else
            {
                problems.Add($"Doppelter Subtask-Name: '{title}'.");
            }
        }

        return titles;
    }

    private static void CheckDependencies(
        List<(string Title, List<string> DependsOn)> candidate,
        List<string> problems)
    {
        var earlier = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (title, dependsOn) in candidate)
        {
            problems.AddRange(dependsOn
                .Where(name => !earlier.Contains(name))
                .Select(name => $"'{title}': dependsOn nennt '{name}', das nicht weiter vorne im Index steht."));
            earlier.Add(title);
        }
    }

    private static void CheckFolders(SubtaskPaths tracking, List<string> titles, List<string> problems)
    {
        problems.AddRange(titles
            .Where(title => SubtaskPaths.IsValidTitle(title) && !HasText(tracking.SubtaskMarkdown(title)))
            .Select(title => $"'{title}': subtask.md fehlt, ist leer oder nicht lesbar."));
    }

    /// <summary>Collects the titles and plan ranges of every batch manifest.</summary>
    private static List<string> ReadManifests(
        SubtaskPaths tracking,
        int? lineCount,
        List<(int From, int To)> ranges,
        List<string> problems)
    {
        var titles = new List<string>();
        string[] files;
        try
        {
            var areas = Path.Combine(tracking.DecompositionDirectory, "areas");
            files = Directory.GetFiles(areas, "*.batch-*.json");
        }
        catch (DirectoryNotFoundException)
        {
            // No manifest at all: the title comparison reports every candidate title.
            return titles;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"Der Ordner der Manifeste ist nicht lesbar: {ex.Message}");
            return titles;
        }

        foreach (var file in files.Order(StringComparer.OrdinalIgnoreCase))
        {
            ReadManifest(file, lineCount, titles, ranges, problems);
        }

        return titles;
    }

    private static void ReadManifest(
        string file,
        int? lineCount,
        List<string> titles,
        List<(int From, int To)> ranges,
        List<string> problems)
    {
        var name = Path.GetFileName(file);
        using var document = ReadJson(file);
        if (document is null || Property(document.RootElement, "subtasks") is not { ValueKind: JsonValueKind.Array } subtasks)
        {
            problems.Add($"Manifest {name} ist nicht lesbar oder hat keine Liste 'subtasks'.");
            return;
        }

        foreach (var item in subtasks.EnumerateArray())
        {
            var title = Text(Property(item, "title"));
            if (title is null)
            {
                problems.Add($"Manifest {name}: ein Eintrag hat keinen 'title'.");
            }
            else
            {
                titles.Add(title);
            }

            AddRange(Property(item, "planLines"), $"Manifest {name} ('{title}')", lineCount, ranges, problems);
        }
    }

    private static void ReadPlanGlobal(
        SubtaskPaths tracking,
        int? lineCount,
        List<(int From, int To)> ranges,
        List<string> problems)
    {
        using var document = ReadJson(Path.Combine(tracking.DecompositionDirectory, "plan-global.json"));
        if (document is null || Property(document.RootElement, "planLines") is not { ValueKind: JsonValueKind.Array } lines)
        {
            problems.Add("plan-global.json fehlt, ist nicht lesbar oder hat keine Liste 'planLines'.");
            return;
        }

        foreach (var item in lines.EnumerateArray())
        {
            AddRange(item, "plan-global.json", lineCount, ranges, problems);
        }
    }

    /// <summary>Adds one <c>a-b</c> range, or reports why it is none.</summary>
    private static void AddRange(
        JsonElement? value,
        string source,
        int? lineCount,
        List<(int From, int To)> ranges,
        List<string> problems)
    {
        var text = Text(value, trim: false);
        var parts = text?.Split('-');

        // NumberStyles.None admits digits only: no sign, no white space.
        if (parts is not [var first, var second]
            || !int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out var from)
            || !int.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out var to)
            || from < 1
            || from > to
            || to > (lineCount ?? int.MaxValue))
        {
            problems.Add($"{source}: ungueltiger Planbereich '{text}'.");
            return;
        }

        ranges.Add((from, to));
    }

    private static void CheckTitleSets(List<string> candidate, List<string> manifests, List<string> problems)
    {
        ReportMissing(manifests, candidate, "Im Index fehlen Subtasks der Manifeste", problems);
        ReportMissing(candidate, manifests, "In den Manifesten fehlen Subtasks des Index", problems);
    }

    private static void ReportMissing(
        List<string> expected,
        List<string> actual,
        string message,
        List<string> problems)
    {
        var missing = expected.Except(actual, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var rest = missing.Count > MaxNamed ? $" und {missing.Count - MaxNamed} weitere" : string.Empty;
        problems.Add($"{message}: {string.Join(", ", missing.Take(MaxNamed))}{rest}.");
    }

    private static void CheckCoverage(string[] plan, List<(int From, int To)> ranges, List<string> problems)
    {
        var runs = UncoveredRuns(plan, ranges);
        problems.AddRange(runs.Take(MaxNamed).Select(run => $"Planzeilen {run.From}-{run.To} sind nicht abgedeckt."));

        if (runs.Count > MaxNamed)
        {
            problems.Add($"Ausserdem {runs.Count - MaxNamed} weitere nicht abgedeckte Planbereiche.");
        }
    }

    /// <summary>
    /// Runs of uncovered lines, from the first to the last non-blank one. Only a covered line ends a run, so a
    /// missing section is one run even when it contains blank lines.
    /// </summary>
    private static List<(int From, int To)> UncoveredRuns(string[] plan, List<(int From, int To)> ranges)
    {
        var covered = new bool[plan.Length];
        foreach (var (from, to) in ranges)
        {
            Array.Fill(covered, true, from - 1, to - from + 1);
        }

        var runs = new List<(int From, int To)>();
        var open = false;
        for (var index = 0; index < plan.Length; index++)
        {
            var uncoveredText = !covered[index] && !string.IsNullOrWhiteSpace(plan[index]);
            if (uncoveredText && open)
            {
                runs[^1] = (runs[^1].From, index + 1);
            }
            else if (uncoveredText)
            {
                runs.Add((index + 1, index + 1));
            }

            open = uncoveredText || (open && !covered[index]);
        }

        return runs;
    }

    private static string[]? ReadPlan(string path)
    {
        try
        {
            return File.ReadLines(path).ToArray();
        }
        catch (Exception ex) when (IsReadError(ex))
        {
            return null;
        }
    }

    private static bool HasText(string path)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(File.ReadAllText(path));
        }
        catch (Exception ex) when (IsReadError(ex))
        {
            return false;
        }
    }

    /// <summary>Null when the file cannot be read or is no JSON.</summary>
    private static JsonDocument? ReadJson(string path)
    {
        try
        {
            return JsonDocument.Parse(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is JsonException || IsReadError(ex))
        {
            return null;
        }
    }

    private static bool IsReadError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    /// <summary>Property of an object, matched case-insensitively like the index reader does.</summary>
    private static JsonElement? Property(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement? value = null;
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(NameOf(property), name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
            }
        }

        return value;
    }

    /// <summary>The property name, or null when it cannot be converted to a string.</summary>
    private static string? NameOf(JsonProperty property)
    {
        try
        {
            return property.Name;
        }
        catch (InvalidOperationException)
        {
            // An escaped lone surrogate parses but cannot be converted to a string.
            return null;
        }
    }

    /// <summary>The string value, or null when the element is absent or not a readable string.</summary>
    private static string? Text(JsonElement? element, bool trim = true)
    {
        if (element is not { ValueKind: JsonValueKind.String } value)
        {
            return null;
        }

        try
        {
            var text = value.GetString();
            return trim ? text?.Trim() : text;
        }
        catch (InvalidOperationException)
        {
            // An escaped lone surrogate parses but cannot be converted to a string.
            return null;
        }
    }
}