using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using CommandAtlas;
using Dalamud.Bindings.ImGui;

unsafe partial class Program
{
    // Use native post-layout geometry. Localized tab titles and table headings change widths.
    private static void ClickItem(Action frame, float x, float y)
    {
        var io = ImGui.GetIO();
        io.AddMousePosEvent(x, y); frame();
        io.AddMouseButtonEvent(0, true); frame();
        io.AddMouseButtonEvent(0, false); frame(); frame();
    }

    private static ImGuiTabBar TabBar()
    {
        var bars = ImGui.GetCurrentContext().TabBars.Buf;
        Check(bars.Size == 1 && bars[0].Tabs.Size == 5, "One tab bar, five tabs without dependencies");
        return bars[0];
    }

    private static void SelectTab(Action frame, int index)
    {
        var bar = TabBar();
        var tab = bar.Tabs[index];
        ClickItem(frame, bar.BarRect.Min.X + tab.Offset + tab.Width / 2, (bar.BarRect.Min.Y + bar.BarRect.Max.Y) / 2);
        Check(TabBar().VisibleTabId == tab.ID, "Selected tab " + index);
    }

    private static ImGuiTable CurrentTable()
    {
        var tables = ImGui.GetCurrentContext().Tables.Buf;
        for (var i = 0; i < tables.Size; i++)
            if (tables[i].LastFrameActive == ImGui.GetFrameCount()) return tables[i];
        throw new Exception("Expected a rendered command reference table.");
    }

    private static string RenderedText(Action draw)
    {
        clipboard = "";
        ImGui.NewFrame();
        ImGui.LogToClipboard();
        draw();
        ImGui.LogFinish();
        ImGui.Render();
        return clipboard;
    }

    private static void CopyRow(Action frame, string expected)
    {
        var table = CurrentTable();
        var last = table.Columns.Data[table.ColumnsCount - 1];
        var calls = Dummy.ProcessCalls;
        clipboard = "";
        ClickItem(frame, last.WorkMinX + 8, table.RowPosY1 + 8);
        Check(clipboard == expected && Dummy.ProcessCalls == calls, "Copy exact command without dispatching " + expected);
    }

    private static void CheckReferenceTab(Plugin plugin, Action frame, Action draw, Action<string> snapshot)
    {
        var loc = typeof(Plugin).Assembly.GetType("CommandAtlas.Loc")!;
        var get = loc.GetMethod("Get")!.CreateDelegate<Func<string, string, string>>();
        var commandsType = typeof(Plugin).Assembly.GetType("Roxyz0501.Dalamud.CommonUi.StandardPluginCommands")!;
        var reference = typeof(Plugin).GetField("commandsTab", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin)!;
        var glyphs = commandsType.GetMethod("GetFontText")!.CreateDelegate<Func<string, string>>(reference);
        SelectTab(frame, 2);
        foreach (var (code, title) in new[] { ("en", "Commands"), ("ja", "コマンド"), ("de", "Befehle"),
            ("fr", "Commandes"), ("ko", "명령어"), ("zh-Hans", "命令"), ("zh-Hant", "指令") })
        {
            Dummy.Config.Language = code;
            ImGui.GetIO().AddMousePosEvent(20, 20);
            frame(); frame(); frame();
            var bar = TabBar();
            string Label(int i) => Marshal.PtrToStringUTF8((nint)(bar.TabsNames.Buf.Data + bar.Tabs[i].NameOffset))!;
            var labels = Enumerable.Range(0, 5).Select(Label).ToArray();
            Check(labels[0] == get(code, "Plugins") + "###Commands" && labels[0] != title + "###Commands" &&
                labels[1] == get(code, "Settings") + "###Settings" && labels[2] == title + "###PluginCommandReference" &&
                labels[3] == get(code, "Language") + "###LanguageSettings" && labels[4] == get(code, "Support") + "###Support",
                "Distinct catalog and command tabs in order " + code);
            Check(bar.VisibleTabId == bar.Tabs[2].ID, "Language switch keeps command tab selected " + code);
            snapshot("reference-" + code);
            var text = RenderedText(draw);
            var table = CurrentTable();
            Check(table.ColumnsCount == 3 && table.CurrentRow == 1, "One command, no subcommand column " + code);
            Check(text.Contains("/commandatlas") && text.Contains(get(code, "CommandHelp")) && !text.Contains("/example"),
                "Localized command reference excludes other plugins " + code);
            var characters = glyphs(code).Distinct().Where(c => !char.IsControl(c)).ToArray();
            foreach (var font in Dummy.Fonts)
                Check(characters.All(c => font.FindGlyphNoFallback(c) != null), "Command glyphs " + code);
            CopyRow(frame, "/commandatlas");
        }
        // Also exercise the actual selector, including the registered help text update.
        SelectTab(frame, 3);
        var barRect = TabBar().BarRect;
        ClickItem(frame, barRect.Min.X + 40, barRect.Max.Y + 14);
        ClickItem(frame, barRect.Min.X + 40, barRect.Max.Y + 45); // Japanese, the first item
        Check(Dummy.Config.Language == "ja" && Dummy.Commands["/commandatlas"].HelpMessage == get("ja", "CommandHelp"),
            "Language selector updates the registered help");
        SelectTab(frame, 2);
        Check(RenderedText(draw).Contains(get("ja", "CommandHelp")), "Reference follows the language selector");
        SelectTab(frame, 0);
        Check(RenderedText(draw).Contains("/example"), "Catalog search remains intact after reference navigation");
        CheckReferenceFixtures(commandsType);
    }

    // Exercise the packaged common renderer without adding test commands to the plugin.
    private static void CheckReferenceFixtures(Type commandsType)
    {
        var rowType = commandsType.Assembly.GetType("Roxyz0501.Dalamud.CommonUi.PluginCommand")!;
        var infoType = commandsType.Assembly.GetType("Roxyz0501.Dalamud.CommonUi.InfoText")!;
        var description = Activator.CreateInstance(infoType, Enumerable.Repeat<object>("Example", 7).ToArray());
        var rows = Array.CreateInstance(rowType, 3);
        rows.SetValue(Activator.CreateInstance(rowType, ["/demo", description, null, null]), 0);
        rows.SetValue(Activator.CreateInstance(rowType, ["/demo", description, new[] { "profile" }, null]), 1);
        rows.SetValue(Activator.CreateInstance(rowType, ["/demo", description, new[] { "profile", "load" }, "\"A B\"  42"]), 2);
        var renderer = commandsType.GetMethod("Draw")!;
        Action<string> Bind(Array commands) =>
            renderer.CreateDelegate<Action<string>>(Activator.CreateInstance(commandsType, [commands]));
        var draw = Bind(rows);
        void DrawFixture()
        {
            ImGui.SetNextWindowPos(new Vector2(30, 30));
            ImGui.SetNextWindowSize(new Vector2(1100, 400));
            if (ImGui.Begin("Fixture", ImGuiWindowFlags.NoSavedSettings)) draw("en");
            ImGui.End();
        }
        void Frame() { ImGui.NewFrame(); DrawFixture(); ImGui.Render(); }
        Frame(); Frame();
        var text = RenderedText(DrawFixture);
        var table = CurrentTable();
        Check(table.ColumnsCount == 5 && table.CurrentRow == 3 && text.Contains("Subcommand 1") && text.Contains("Subcommand 2"),
            "Fixture has one column per subcommand depth");
        CopyRow(Frame, "/demo profile load \"A B\"  42");
        draw = Bind(Array.CreateInstance(rowType, 0));
        Check(RenderedText(DrawFixture).Contains("This plugin has no commands."), "Empty reference uses shared empty message");
    }
}
