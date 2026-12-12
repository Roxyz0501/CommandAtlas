using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CommandAtlas;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;

// Run with --benchmark in a separate process. Translation is enabled only during
// search, so the fixture never schedules an external request.
internal static class CatalogBenchmark
{
    public static void SeedTranslations()
    {
        var expires = DateTime.UtcNow.AddDays(1);
        var fixture = Enumerable.Range(0, 128).ToDictionary(
            i => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"google-ja-v1:Open panel {i}"))),
            i => new { Text = $"設定 {i}", Expires = expires });
        Directory.CreateDirectory(Dummy.CacheDirectory);
        File.WriteAllText(Path.Combine(Dummy.CacheDirectory, "translations-google-ja-v1.json"), JsonSerializer.Serialize(fixture));
    }

    public static void Run(Plugin plugin, bool seeded)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        Action Bind(string method) => typeof(Plugin).GetMethod(method, flags)!.CreateDelegate<Action>(plugin);
        var reload = Bind("Reload");
        var filter = Bind("Filter");
        var draw = Bind("Draw");
        var search = typeof(Plugin).GetField("search", flags)!;
        var results = typeof(Plugin).GetField("filtered", flags)!;
        for (var i = 0; i < 128; i++)
        {
            var root = $"/demo{i:D3}";
            Dummy.Commands.Add(root, new CommandInfo((_, _) => { })
            {
                HelpMessage = $"{root} open - Open panel {i}\n{root} set <name> - Select profile {i}"
            });
        }
        reload();
        ImGui.GetIO().Fonts.Build();
        Measure("Reload", 24, reload);
        string[] queries = ["/d", "/demo0", "open", "panel 12", "missing", "SELECT profile", "設定", ""];
        var position = 0;
        void Search()
        {
            search.SetValue(plugin, queries[position++ % queries.Length]);
            filter();
        }
        Measure("Search", 400, Search);
        Dummy.Config.JapaneseDescriptions = true;
        Measure(seeded ? "Search with 128 translations" : "Search with translation (empty cache)", 80, Search);
        int Matches()
        {
            var rows = (Array)results.GetValue(plugin)!;
            if (rows.Length == 0) return 0;
            if (rows.Length != 1) throw new Exception("Unexpected matching plugins");
            var row = rows.GetValue(0)!;
            return ((Array)row.GetType().GetField("Item2")!.GetValue(row)!).Length;
        }
        search.SetValue(plugin, "設定");
        filter();
        if (Matches() != (seeded ? 128 : 0)) throw new Exception("Translation lookup mismatch");
        Dummy.Config.JapaneseDescriptions = false;
        search.SetValue(plugin, "/demo");
        filter();
        if (Matches() != 384) throw new Exception("Expected 384 rows");
        Dummy.Commands["/commandatlas"].Handler("/commandatlas", "");
        var reads = Dummy.CommandReads;
        Measure("Frame", 60, () => { ImGui.NewFrame(); draw(); ImGui.Render(); });
        if (reads != Dummy.CommandReads || ImGui.GetDrawData().TotalVtxCount == 0) throw new Exception("Unexpected frame");
        Console.WriteLine($"Frame vertices {ImGui.GetDrawData().TotalVtxCount}, registry reads {Dummy.CommandReads - reads}");
    }

    private static void Measure(string label, int count, Action run)
    {
        for (var i = 0; i < 16; i++) run();
        var time = new double[7];
        var bytes = new long[7];
        for (var i = 0; i < time.Length; i++)
        {
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            for (var n = 0; n < count; n++) run();
            time[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / count;
            bytes[i] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / count;
        }
        Array.Sort(time);
        Array.Sort(bytes);
        Console.WriteLine($"{label} median {time[3]:F2} us, {bytes[3]} B/op");
    }
}
