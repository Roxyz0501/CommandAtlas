using System.Text.RegularExpressions;

namespace CommandAtlas;

internal static class CommandCatalog
{
    private static readonly System.Buffers.SearchValues<char> Placeholders = System.Buffers.SearchValues.Create("<>[]{}|");
    private static ReadOnlySpan<char> RootSpan(string text)
    {
        var span = text.AsSpan().Trim();
        var end = span.IndexOf(' ');
        return end < 0 ? span : span[..end];
    }
    public static string Root(string text) => RootSpan(text).ToString();
    public static bool SameRoot(string left, string right) => RootSpan(left).SequenceEqual(RootSpan(right));
    public static bool ValidText(string text)
    {
        if (text.Length is 0 or > 1024 || text[0] != '/') return false;
        foreach (var ch in text) if (char.IsControl(ch)) return false;
        return true;
    }
    public static bool Executable(string text) => ValidText(text) && !text.AsSpan().ContainsAny(Placeholders);

    // Only explicit full commands at the start of help lines are extracted. No guessing from prose.
    public static CommandRow[] Expand(CommandRow[] registered, string pluginId, IEnumerable<CommandPreset> presets)
    {
        if (registered.Length == 0) return [];
        var result = new List<CommandRow>(registered.Length);
        var seen = new HashSet<string>(registered.Length, StringComparer.Ordinal);
        var roots = new Dictionary<string, bool>(registered.Length, StringComparer.Ordinal);
        foreach (var row in registered) roots.TryAdd(row.Command, row.Hidden);
        var lookup = roots.GetAlternateLookup<ReadOnlySpan<char>>();
        foreach (var row in registered)
        {
            if (seen.Add(row.Command)) result.Add(row);
            if (!row.Help.Contains('/')) continue;
            foreach (var line in row.Help.Replace("\r", "").Split('\n').Take(256))
            {
                var match = Regex.Match(line.Trim(), @"^(?:[-*]\s+|Usage:\s*|使用例[:：]\s*)?`?(?<command>/[^\s`]+\s+[^`]+?)(?:`|\s+[-–—]\s+|\s*:\s+|$)(?<help>.*)$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
                if (!match.Success) continue;
                var command = match.Groups["command"].Value.Trim();
                // A bare sentence after a slash command is ambiguous. Accept explicit argument syntax or separated descriptions only.
                var root = RootSpan(command);
                if (!ValidText(command) || root.Length == command.Length || !lookup.TryGetValue(root, out var hidden)) continue;
                if (match.Groups["help"].Value.Length == 0 && !line.Contains('`') && !line.TrimStart().StartsWith("Usage:", StringComparison.Ordinal) && command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 2) continue;
                if (seen.Add(command)) result.Add(new(command, match.Groups["help"].Value.Trim(), hidden, "FromHelp"));
            }
        }
        foreach (var preset in presets.Take(256).Where(p => p.PluginId == pluginId))
            if (ValidText(preset.Command) && lookup.TryGetValue(RootSpan(preset.Command), out var hidden) && seen.Add(preset.Command))
                result.Add(new(preset.Command, preset.Help, hidden, "Manual", preset.Id));
        return result.ToArray();
    }
}
