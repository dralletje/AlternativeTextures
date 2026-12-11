using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Tools;

namespace AlternativeTextures.App;

internal class ToolPatch(IModHelper _helper)
{
    private readonly Type _object = typeof(Tool);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(Item), nameof(GenericTool.canBeTrashed), null),
            postfix: new HarmonyMethod(this.GetType(), nameof(CanBeTrashedPostfix))
        );
        harmony.Patch(
            AccessTools.Method(
                _object,
                nameof(GenericTool.beginUsing),
                [typeof(GameLocation), typeof(int), typeof(int), typeof(Farmer)]
            ),
            prefix: new HarmonyMethod(this.GetType(), nameof(BeginUsingPrefix))
        );
    }

    /// Tools are by default not trashable, this is hardcoded.
    /// So we need to manually override that...
    [HarmonyPriority(Priority.Last)]
    private static void CanBeTrashedPostfix(Item __instance, ref bool __result)
    {
        if (
            __instance is StardewValley.Tools.GenericTool tool
            && (
                tool.QualifiedItemId
                is AlternativeTextures.TOOL_ID_PAINT_BUCKET
                    or AlternativeTextures.TOOL_ID_SCISSORS
                    or AlternativeTextures.PAINT_BRUSH_FILLED_ID
                    or AlternativeTextures.PAINT_BRUSH_EMPTY_ID
                    or AlternativeTextures.TOOL_ID_SPRAY_CAN
                    or AlternativeTextures.TOOL_ID_CATALOGUE
            )
        )
        {
            __result = true;
        }
    }

    private static bool BeginUsingPrefix(
        GenericTool __instance,
        ref bool __result,
        GameLocation location,
        int x,
        int y,
        Farmer who
    )
    {
        if (who != Game1.player)
        {
            return true;
        }

        if (__instance.QualifiedItemId is AlternativeTextures.TOOL_ID_PAINT_BUCKET)
        {
            __result = true;
            return UsePaintBucket(location, x, y, who);
        }

        if (__instance.QualifiedItemId is AlternativeTextures.TOOL_ID_SCISSORS)
        {
            __result = true;
            return UseScissors(location, x, y, who);
        }

        if (__instance.QualifiedItemId is AlternativeTextures.TOOL_ID_SPRAY_CAN)
        {
            __result = true;
            return CancelUsing(who);
        }

        if (
            __instance.QualifiedItemId
            is AlternativeTextures.PAINT_BRUSH_FILLED_ID
                or AlternativeTextures.PAINT_BRUSH_EMPTY_ID
        )
        {
            __result = true;
            return CancelUsing(who);
        }

        if (__instance.QualifiedItemId is AlternativeTextures.TOOL_ID_CATALOGUE)
        {
            __result = true;
            return CancelUsing(who);
        }

        return true;
    }

    internal static bool UsePaintBucket(GameLocation location, int x, int y, Farmer who, bool isSprayCan = false)
    {
        return CancelUsing(who);
    }

    private static bool UseScissors(GameLocation location, int x, int y, Farmer who)
    {
        return CancelUsing(who);
    }

    internal static bool UseTextureCatalogue(Farmer who)
    {
        /// TODO Open the texture catalogue once it is reimplemented
        return CancelUsing(who);
    }

    private static bool CancelUsing(Farmer who)
    {
        who.CanMove = true;
        who.UsingTool = false;
        return false;
    }
}
