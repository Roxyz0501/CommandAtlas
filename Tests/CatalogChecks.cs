using CommandAtlas;

static class CatalogChecks
{
    public static void Run(Action<bool, string> check)
    {
        CommandRow[] mixed = [new("/one", "panel", false), new("/two", "panel quick", true),
            new("/three", "menu", false), new("/four", "panel", false), new("/five", "quick", false)];
        PluginRow[] plugins = [
            new("A", "Tools", "Shortcut", "", true, mixed),
            new("B", "tools", "Alias", "", true, [new("/secret", "quick", true)]),
            new("C", "Alpha", "Menu", "", true, []),
            new("D", "Disabled", "panel", "", false, mixed),
            new("E", "Beta", "Shortcut", "", true, mixed[..2])
        ];
        var catalog = new Catalog(plugins);
        static string Translate(string s) => s switch { "menu" => "設定", "Alias" => "別名", _ => s };
        foreach (var hidden in new[] { false, true })
        foreach (var translated in new[] { false, true })
        foreach (var term in new[] { "", "   ", "TOols", " B ", "shortcut", "/", "quick", "Menu", "panel", "/one", " /TwO ", "five", "設定", "別名", "missing" })
        {
            var query = term.Trim();
            bool Match(string s) => s.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (translated && Translate(s).Contains(query, StringComparison.OrdinalIgnoreCase));
            // Reference semantics from 1.1.0.2, including stable ordering of equal names.
            var expected = plugins.Where(p => p.Loaded).Select(p =>
            {
                var whole = Match(p.Name) || Match(p.Description) || Match(p.Id);
                var rows = p.Commands.Where(c => (hidden || !c.Hidden) && (whole || Match(c.Command) || Match(c.Help))).ToArray();
                return (p, rows, show: whole || rows.Length != 0);
            }).Where(x => x.show).OrderBy(x => x.p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            var actual = catalog.Filter(term, hidden, translated ? Translate : null);
            check(actual.Length == expected.Length && actual.Zip(expected).All(x =>
                x.First.Plugin == x.Second.p && x.First.Commands.SequenceEqual(x.Second.rows)), $"Filter {term} {hidden} {translated}");
        }

        CommandRow[] roots = [new("/x", "/z open - Hidden\r\n/y stop - Unknown", false),
            new("/z", "", true), new("/z", "", false)];
        var preset = new CommandPreset { PluginId = "A", Command = "/z close" };
        var expanded = CommandCatalog.Expand(roots, "A", [preset]);
        check(expanded.Select(c => c.Command).SequenceEqual(["/x", "/z open", "/z", "/z close"]), "Registered roots only, stable expansion and duplicate removal");
        check(expanded.Skip(1).All(c => c.Hidden) && expanded[^1].PresetId == preset.Id, "Inherited first registration visibility and preset identity");
        check(CommandCatalog.Expand(roots, "A", Enumerable.Repeat(new CommandPreset(), 256).Append(preset)).Length == 3, "Global preset limit before scoping");
        check(CommandCatalog.Expand([], "A", [preset]).Length == 0, "No orphan presets");
        foreach (var text in new[] { "", " /z arg ", "/z", "/Z", "/z\targ", "/z\r\n/other", "/z <name>", "/z [a]", "/z a|b", "/z {a}", "/z " + new string('a', 1021), "/z " + new string('a', 1022) })
        {
            var root = text.Trim().Split(' ', 2)[0];
            check(CommandCatalog.Root(text) == root && CommandCatalog.SameRoot(text, "/z arg") == (root == "/z"), "Root comparison");
            var valid = text.Length is > 0 and <= 1024 && text.StartsWith('/') && !text.Any(char.IsControl);
            check(CommandCatalog.Executable(text) == (valid && text.IndexOfAny("<>[]{}|".ToCharArray()) < 0), "Execution guards");
        }
    }
}
