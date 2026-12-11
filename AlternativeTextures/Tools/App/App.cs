using System;
using AlternativeTextures.App.Tools;
using AlternativeTextures.CustomToolMod;
using HarmonyLib;
using Incubator;
using StardewModdingAPI;

namespace AlternativeTextures.App;

/// The tools that open menus (paint bucket, paint brushes), registered with the custom tool registry
class App(IModHelper Helper, IMonitor Monitor, IManifest ModManifest, ICustomToolMod customToolMod)
{
    public IDisposable? Entry()
    {
        try
        {
            var harmony = new Harmony(ModManifest.UniqueID);
            // Paint tool related patches
            new ToolPatch(Helper).Apply(harmony);
        }
        catch (Exception e)
        {
            Monitor.Log($"Issue with Harmony patching: {e}", LogLevel.Error);
        }

        customToolMod.Register(
            AlternativeTextures.PAINT_BRUSH_EMPTY_ID,
            (tool) => new PaintBrushEmptyTool(Helper, tool)
        );
        customToolMod.Register(
            AlternativeTextures.PAINT_BRUSH_FILLED_ID,
            (tool) => new PaintBrushFilledTool(Helper, tool)
        );
        customToolMod.Register(AlternativeTextures.TOOL_ID_PAINT_BUCKET, (tool) => new PaintBucketTool(Helper, tool));

        return new ActionDisposable(() => { });
    }
}
