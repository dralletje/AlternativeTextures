using AlternativeTextures;
using AlternativeTexturesPaintTools.Tools;
using AlternativeTexturesPaintTools.UI;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTexturesPaintTools;

/// The tools a player chooses skins with (the paint bucket, scissors and brushes) and their menus
public sealed class ModEntry : StardewModdingAPI.Mod
{
    public override void Entry(IModHelper helper)
    {
        Mod.Helper = helper;

#if DEBUG
        new DebugCommands(helper).Register();
#endif
#if INGAME_TESTS
        new AlternativeTextures.InGameTests.TestRunner(helper, Monitor, InGameTests.AllTests.Get(helper.ModRegistry), after: "PeacefulEnd.AlternativeTextures").Start();
#endif

        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            if (helper.ModRegistry.GetApi<IAlternativeTexturesApi>("PeacefulEnd.AlternativeTextures") is not { } skins)
            {
                Monitor.Log("This version of Alternative Textures doesn't let other mods choose skins, so the paint tools do nothing.", LogLevel.Error);
                return;
            }
            Mod.Skins = skins;
            StartTools();
        };
    }

    void StartTools()
    {
        Helper.Events.GameLoop.UpdateTicking += (_, _) =>
        {
            if (Game1.options is { } options && Game2.SnappyMenus.Value != options.SnappyMenus)
                Game2.SnappyMenus.Value = options.SnappyMenus;
        };

        /// Menus replaced via `Game1.activeClickableMenu = ...` get no exit callback,
        /// so release their signal subscriptions here.
        Helper.Events.Display.MenuChanged += (_, e) =>
        {
            if (e.OldMenu is LayoutMenu oldMenu && !ReferenceEquals(e.OldMenu, e.NewMenu))
                oldMenu.DisposeRenderWatcher();
        };

        new ToolPatch().Apply(new Harmony(ModManifest.UniqueID));

        var customTools = new CustomToolMod.CustomToolMod(Helper, ModManifest);
        customTools.Entry();
        customTools.Register(ToolIds.PAINT_BRUSH_EMPTY_ID, tool => new PaintBrushEmptyTool());
        customTools.Register(ToolIds.PAINT_BRUSH_FILLED_ID, tool => new PaintBrushFilledTool(Helper, tool));
        customTools.Register(ToolIds.TOOL_ID_PAINT_BUCKET, tool => new PaintBucketTool(Helper));
        customTools.Register(ToolIds.TOOL_ID_SCISSORS, tool => new ScissorsTool(Helper));
    }
}
