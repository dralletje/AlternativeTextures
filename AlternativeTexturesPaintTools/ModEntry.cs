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
        new TestRunner(helper, Monitor, InGameTests.AllTests.Get(helper.ModRegistry), OurNamespaces, after: "PeacefulEnd.AlternativeTextures").Start();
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
        var harmony = new Harmony(ModManifest.UniqueID);
        harmony.Patch(AccessTools.Method(typeof(Item), nameof(Item.canBeTrashed)), postfix: new HarmonyMethod(GetType(), nameof(CanBeTrashed)));

        LayoutMenu.Start(Helper);

        var tools = new CustomTools(Helper);
        tools.Start(harmony);
        tools.Register(ToolIds.PAINT_BRUSH_EMPTY_ID, _ => new PaintBrushEmptyTool());
        tools.Register(ToolIds.PAINT_BRUSH_FILLED_ID, brush => new PaintBrushFilledTool(Helper, brush));
        tools.Register(ToolIds.TOOL_ID_PAINT_BUCKET, _ => new PaintBucketTool(Helper));
        tools.Register(ToolIds.TOOL_ID_SCISSORS, _ => new ScissorsTool(Helper));
    }

    /// The game never lets you throw away tools
    [HarmonyPriority(Priority.Last)]
    static void CanBeTrashed(Item __instance, ref bool __result) =>
        __result |= ToolIds.IsPaintTool(__instance) || ToolIds.IsRemovedTool(__instance);
}
