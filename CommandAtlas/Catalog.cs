namespace CommandAtlas;

internal sealed record CommandRow(string Command, string Help, bool Hidden, string Origin = "Registered", string? PresetId = null);
internal sealed record PluginRow(string Id, string Name, string Description, string IconUrl, bool Loaded, CommandRow[] Commands);

// Rows and command arrays are immutable for the lifetime of a catalog snapshot.
internal sealed class Catalog
{
    private readonly (PluginRow Plugin, CommandRow[] Commands)[] all, visible;

    public Catalog(PluginRow[] plugins)
    {
        Source = plugins;
        var sorted = plugins.Where(p => p.Loaded).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        all = new (PluginRow, CommandRow[])[sorted.Length];
        visible = new (PluginRow, CommandRow[])[sorted.Length];
        for (var i = 0; i < sorted.Length; i++)
        {
            var p = sorted[i];
            all[i] = (p, p.Commands);
            visible[i] = (p, Array.Exists(p.Commands, c => c.Hidden)
                ? Array.FindAll(p.Commands, c => !c.Hidden) : p.Commands);
        }
    }

    public PluginRow[] Source { get; }

    public (PluginRow Plugin, CommandRow[] Commands)[] Filter(string query, bool hidden, Func<string, string>? translate = null)
    {
        query = query.Trim();
        var source = hidden ? all : visible;
        if (query.Length == 0) return source;
        bool Match(string text)
        {
            if (text.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
            var translated = translate?.Invoke(text);
            return translated != null && !ReferenceEquals(text, translated) &&
                translated.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        var result = new List<(PluginRow, CommandRow[])>();
        foreach (var (plugin, commands) in source)
        {
            if (Match(plugin.Name) || Match(plugin.Description) || Match(plugin.Id))
            {
                result.Add((plugin, commands));
                continue;
            }

            // Share the original array for full matches. Allocate only for partial results.
            List<CommandRow>? matches = null;
            var count = 0;
            for (var i = 0; i < commands.Length; i++)
            {
                var command = commands[i];
                if (!Match(command.Command) && !Match(command.Help)) continue;
                if (matches == null && i != count)
                    matches = [.. commands.AsSpan(0, count)];
                matches?.Add(command);
                count++;
            }
            if (count != 0)
                result.Add((plugin, matches?.ToArray() ?? (count == commands.Length ? commands : commands[..count])));
        }
        return result.ToArray();
    }
}
