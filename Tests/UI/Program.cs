using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using CommandAtlas;

unsafe partial class Program
{
    private static string clipboard = "";
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void CaptureClipboard(void* _, byte* value) => clipboard = Marshal.PtrToStringUTF8((nint)value) ?? "";
    static T Stub<T>() where T : class => DispatchProxy.Create<T, Dummy>();
    static int checks;
    static void Check(bool value, string label) { checks++; if (!value) throw new Exception(label); }
    static void Main(string[] args)
    {
        var output = Path.GetFullPath(args[0]); Directory.CreateDirectory(output); Dummy.CacheDirectory = Path.Combine(output, "cache-" + Guid.NewGuid().ToString("N"));
        ImGui.CreateContext(); var io = ImGui.GetIO(); io.DisplaySize = new(1440, 900); io.DeltaTime = 1f / 60; io.ConfigInputTrickleEventQueue = false;
        io.SetClipboardTextFn = (void*)(delegate* unmanaged[Cdecl]<void*, byte*, void>)&CaptureClipboard;
        try { Run(args, output, io); }
        finally { ImGui.DestroyContext(); foreach (var pin in Dummy.Pins) pin.Free(); }
    }
    static void Run(string[] args, string output, ImGuiIOPtr io)
    {
        var seeded = args.Contains("--benchmark") && args.Contains("--seed-translations");
        if (seeded) CatalogBenchmark.SeedTranslations();
        using (var plugin = new Plugin(Stub<IDalamudPluginInterface>(), Stub<ICommandManager>(), Stub<IClientState>(), Stub<ITextureProvider>(), Stub<ITextureSubstitutionProvider>(), Stub<IPluginLog>(), Stub<IFramework>(), Stub<IGameLifecycle>()))
        {
            var type = typeof(Plugin);
            var persistence = type.GetField("settings", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            void Edit(Action<Configuration> edit) => persistence.GetType().GetMethod("Edit")!.Invoke(persistence, [edit]);
            long Writes() => (long)persistence.GetType().GetProperty("Writes")!.GetValue(persistence)!;
            Edit(c => c.Language = "ja");
            Dummy.Events["Logout"]!.DynamicInvoke(0, 0);
            Check(Writes() == 1, "Registered logout flushes pending settings");
            Edit(c => c.ShowHidden = true);
            Dummy.Shutdown.Cancel(); Dummy.Unloading.Cancel();
            Check(Writes() == 2, "Normal shutdown and unload tokens coalesce flush");
            Edit(c => c.ShowHidden = false);
            Dummy.Config = (Configuration)type.GetField("config", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            object? Invoke(string method) => type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(plugin, null);
            if (args.Contains("--benchmark"))
            {
                CatalogBenchmark.Run(plugin, seeded);
                return;
            }
            Invoke("Reload"); // Build fonts outside the native frame, as the host's managed atlas does.
            var visibleRows = (Array)type.GetField("filtered", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            Check(visibleRows.Length == 2, "Stopped plugin excluded");
            type.GetField("search", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, "/example"); Invoke("Filter");
            io.Fonts.Build();
            var loc = type.Assembly.GetType("CommandAtlas.Loc")!;
            var text = (string)loc.GetProperty("FontText")!.GetValue(null)!;
            foreach (var font in Dummy.Fonts)
                foreach (var ch in text.Distinct().Where(c => !char.IsControl(c))) Check(font.FindGlyphNoFallback(ch) != null, $"Glyph {ch}");
            var textures = new Dictionary<ulong, (nint, int, int)>();
            for (var i = 0; i < io.Fonts.Textures.Size; i++)
            {
                byte* pixels; int w = 0, h = 0, bpp = 0; io.Fonts.GetTexDataAsRGBA32(i, &pixels, &w, &h, &bpp);
                io.Fonts.SetTexID(i, new ImTextureID((ulong)i + 1)); textures[(ulong)i + 1] = ((nint)pixels, w, h);
            }
            void Frame() { ImGui.NewFrame(); Invoke("Draw"); ImGui.Render(); }
            void Click(float x, float y) => ClickItem(Frame, x, y);
            Dummy.Commands["/commandatlas"].Handler("/commandatlas", "");
            Frame(); Frame();
            foreach (var code in new[] { "ja", "en", "de", "fr", "ko", "zh-Hans", "zh-Hant" })
            {
                Dummy.Config.Language = code;
                Frame(); Frame(); Frame();
                Check(ImGui.GetDrawData().TotalVtxCount > 0, "Draw " + code);
                Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, code + ".bmp"));
            }
            Check(Dummy.CatalogReads == 1 && Dummy.CommandReads == 1, "Unchanged rendering has no catalog reads");
            Dummy.Config.Language = "ja"; Frame(); Frame();
            Click(765, 303);
            Check(clipboard == "/example" && Dummy.Executions == 0, "Copy button copies without executing");
            type.GetField("copiedUntil", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, DateTime.MinValue); Frame(); Frame();
            Click(718, 368);
            Check(Dummy.Executions == 1 && Dummy.Executed == "/example stop", "Run button executes subcommand once after drawing");
            type.GetField("copiedUntil", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, DateTime.MinValue); Frame(); Frame();
            Click(718, 437);
            Check(Dummy.Executions == 1, "Run button disabled for incomplete argument template");
            Check(Dummy.CommandReads == 2, "One execution adds exactly one registry read");
            Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "copy-ja.bmp"));
            var saves = Dummy.SaveCount;
            Dummy.Config.Language = "en"; Frame(); Frame();
            SelectTab(Frame, 1); // Settings tab.
            Frame(); Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, "settings.bmp"));
            CheckReferenceTab(plugin, Frame, () => Invoke("Draw"),
                name => Renderer.Render(ImGui.GetDrawData(), textures, Path.Combine(output, name + ".bmp")));
            Check(Dummy.SaveCount == saves && Writes() == 2, "Tab navigation has no saves");
            // Filtering reads the snapshot only, without reading Dalamud again.
            type.GetField("search", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, "/example"); Invoke("Filter");
            Check(Dummy.CatalogReads == 1 && Dummy.CommandReads == 2, "Search reads snapshot only");
            Check(Dummy.SaveCount == saves && Writes() == 2, "Search has no writes");
            var execute = type.GetMethod("Execute", BindingFlags.NonPublic | BindingFlags.Instance)!;
            Check((bool)execute.Invoke(plugin, ["ExampleTools", "/example stop"])! && Dummy.Executed == "/example stop", "Dispatches exact command with arguments");
            var count = Dummy.Executions;
            Check(!(bool)execute.Invoke(plugin, ["ExampleTools", "/example <name>"])! && Dummy.Executions == count, "Placeholder execution rejected");
            Check(!(bool)execute.Invoke(plugin, ["WrongOwner", "/example"])! && Dummy.Executions == count, "Changed command owner rejected");
            var drafts = (Dictionary<(string, string), string>)type.GetField("drafts", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
            drafts[("ExampleTools", "/example")] = "/example edited";
            drafts[("OldOwner", "/example")] = "/example removed";
            drafts[("ExampleTools", "/removed")] = "/removed";
            Invoke("Reload");
            Check(drafts.Count == 1 && drafts[("ExampleTools", "/example")] == "/example edited", "Reload keeps only same-owner drafts");
            var registry = Dummy.CommandReads;
            var searches = type.GetField("search", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var filtered = type.GetField("filtered", BindingFlags.NonPublic | BindingFlags.Instance)!;
            searches.SetValue(plugin, "/newcmd");
            Invoke("Filter");
            Check(((Array)filtered.GetValue(plugin)!).Length == 0 && registry == Dummy.CommandReads, "Missing command stays local");
            Dummy.Commands.Add("/newcmd", new CommandInfo((_, _) => { }) { ShowInHelp = false });
            Invoke("Reload");
            Check(((Array)filtered.GetValue(plugin)!).Length == 0, "New hidden registration stays hidden");
            Dummy.Config.ShowHidden = true;
            Invoke("Filter");
            Check(((Array)filtered.GetValue(plugin)!).Length == 1 && Dummy.CommandReads == registry + 1, "Hidden toggle uses refreshed index");
            Dummy.Commands.Remove("/newcmd");
            Dummy.Config.ShowHidden = false;
            Invoke("Reload");
            Check(((Array)filtered.GetValue(plugin)!).Length == 0 && Writes() == 2, "Removed command disappears without writes");
        }
        Check(Dummy.Commands.Count == 1 && Dummy.Commands.ContainsKey("/example"), "Dispose removes only own command");
        Check(Dummy.Events.Values.All(d => d == null), "All registered plugin events detached on Dispose");
        Console.WriteLine($"Passed {checks} glyph, production-rendering, lifecycle and access-count checks.");
    }
}

public unsafe class Dummy : DispatchProxy
{
    public static Dictionary<string, Delegate?> Events = new();
    public static CancellationTokenSource Shutdown = new(), Unloading = new();
    public static Configuration Config = new() { Language = "ja" };
    public static string CacheDirectory = "";
    public static int SaveCount, CatalogReads, CommandReads;
    public static string Executed = "";
    public static int Executions, ProcessCalls;
    public static Dictionary<string, IReadOnlyCommandInfo> Commands = new() { ["/example"] = new CommandInfo((command, args) => { Executions++; Executed = command + (args.Length > 0 ? " " + args : ""); }) { HelpMessage = "/example stop - Stop the task\n/example start <name> - Start a task" } };
    public static List<ImFontPtr> Fonts = [];
    public static List<GCHandle> Pins = [];
    public ImFontPtr Font;
    public string Id = "";
    static IExposedPlugin Exposed(string id)
    {
        var value = DispatchProxy.Create<IExposedPlugin, Dummy>(); ((Dummy)(object)value).Id = id; return value;
    }
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method!.Name.StartsWith("add_")) { var key = method.Name[4..]; Events[key] = Delegate.Combine(Events.GetValueOrDefault(key), (Delegate)args![0]!); return null; }
        if (method.Name.StartsWith("remove_")) { var key = method.Name[7..]; Events[key] = Delegate.Remove(Events.GetValueOrDefault(key), (Delegate)args![0]!); return null; }
        switch (method.Name)
        {
            case "get_GameShuttingDownToken": return Shutdown.Token;
            case "get_DalamudUnloadingToken": return Unloading.Token;
            case "GetPluginConfig": return Config;
            case "get_ConfigFile": return new FileInfo(Path.Combine(CacheDirectory, "CommandAtlas.json"));
            case "GetPluginConfigDirectory": return CacheDirectory;
            case "get_AssemblyLocation": return new FileInfo(typeof(Plugin).Assembly.Location);
            case "GetFromFile": return DispatchProxy.Create(method.ReturnType, typeof(Dummy));
            case "get_InstalledPlugins": CatalogReads++; return new[] { Exposed("ExampleTools"), Exposed("StoppedTools"), Exposed("CommandAtlas") };
            case "GetPlugin": return Exposed((Assembly)args![0]! == typeof(Plugin).Assembly ? "CommandAtlas" : "ExampleTools");
            case "get_InternalName": return Id;
            case "get_Name": return Id == "ExampleTools" ? "Example Tools" : Id == "StoppedTools" ? "Stopped Tools" : "Command Atlas";
            case "get_IsLoaded": return Id != "StoppedTools";
            case "get_Manifest": var manifest = DispatchProxy.Create(method.ReturnType, typeof(Dummy)); ((Dummy)manifest).Id = Id; return manifest;
            case "get_Description": return Id == "CommandAtlas" ? "Browse and copy commands grouped by plugin." : "Example plugin description / プラグインの説明";
            case "get_Commands": CommandReads++; return new ReadOnlyDictionary<string, IReadOnlyCommandInfo>(Commands);
            case "ProcessCommand": ProcessCalls++; var split = ((string)args![0]!).Split(' ', 2); if (!Commands.TryGetValue(split[0], out var info)) return false; info.Handler(split[0], split.Length > 1 ? split[1] : ""); return true;
            case "SavePluginConfig": SaveCount++; return null;
            case "AddHandler": return Commands.TryAdd((string)args![0]!, (CommandInfo)args[1]!);
            case "RemoveHandler": return Commands.Remove((string)args![0]!);
            case "get_UiBuilder": case "get_FontAtlas": return DispatchProxy.Create(method.ReturnType, typeof(Dummy));
            case "get_BuildStep": return FontAtlasBuildStep.PreBuild;
            case "NewDelegateFontHandle":
                var toolkit = DispatchProxy.Create<IFontAtlasBuildToolkitPreBuild, Dummy>();
                ((FontAtlasBuildStepDelegate)args![0]!)(toolkit);
                var handle = DispatchProxy.Create<IFontHandle, Dummy>(); ((Dummy)(object)handle).Font = Fonts.Last(); return handle;
            case "AddDalamudAssetFont":
                var safe = (SafeFontConfig)args![1]!;
                var pin = GCHandle.Alloc(safe.GlyphRanges, GCHandleType.Pinned); Pins.Add(pin);
                var native = ImGui.ImFontConfig();
                native.FontDataOwnedByAtlas = true; native.OversampleH = 2; native.OversampleV = 1; native.RasterizerMultiply = 1; native.GlyphMaxAdvanceX = float.MaxValue; native.FontNo = safe.FontNo;
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher/dalamudAssets/dev/UIRes/NotoSansCJK-Regular.ttc");
                var font = ImGui.GetIO().Fonts.AddFontFromFileTTF(path, safe.SizePx, native, (ushort*)pin.AddrOfPinnedObject());
                native.Destroy(); Fonts.Add(font); return font;
            case "Push": ImGui.PushFont(Font); return new PopFont();
        }
        return method.ReturnType == typeof(void) ? null : method.ReturnType.IsValueType ? Activator.CreateInstance(method.ReturnType) : null;
    }
    private sealed class PopFont : IDisposable { public void Dispose() => ImGui.PopFont(); }
}
