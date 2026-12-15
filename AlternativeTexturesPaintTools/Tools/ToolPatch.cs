using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Tools;

namespace AlternativeTexturesPaintTools.Tools;

internal class ToolPatch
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
        harmony.Patch(
            AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.checkAction),
                [typeof(xTile.Dimensions.Location), typeof(xTile.Dimensions.Rectangle), typeof(Farmer)]
            ),
            prefix: new HarmonyMethod(GetType(), nameof(CheckActionPrefix))
        );
        harmony.Patch(
            AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.LowPriorityLeftClick),
                [typeof(int), typeof(int), typeof(Farmer)]
            ),
            prefix: new HarmonyMethod(GetType(), nameof(LowPriorityLeftClickPrefix))
        );
        harmony.Patch(
            AccessTools.Method(typeof(GameLocation), nameof(GameLocation.leftClick), [typeof(int), typeof(int), typeof(Farmer)]),
            prefix: new HarmonyMethod(GetType(), nameof(LowPriorityLeftClickPrefix))
        );
    }

    private static bool CheckActionPrefix(
        GameLocation __instance,
        ref bool __result,
        xTile.Dimensions.Location tileLocation,
        xTile.Dimensions.Rectangle viewport,
        Farmer who
    )
    {
        if (Game1.didPlayerJustRightClick())
        {
            return true;
        }

        if (ToolIds.IsPaintTool(who.CurrentTool))
        {
            var position =
                (!Game1.wasMouseVisibleThisFrame)
                    ? Game1.player.GetToolLocation()
                    : new Vector2(Game1.getOldMouseX() + Game1.viewport.X, Game1.getOldMouseY() + Game1.viewport.Y);
            who.CurrentTool.beginUsing(__instance, (int)position.X, (int)position.Y, who);
            __result = false;
            return false;
        }

        return true;
    }

    private static bool LowPriorityLeftClickPrefix(GameLocation __instance, ref bool __result, int x, int y, Farmer who)
    {
        if (ToolIds.IsPaintTool(who.CurrentTool))
        {
            __result = false;
            return false;
        }

        return true;
    }

    /// Tools are by default not trashable, this is hardcoded.
    /// So we need to manually override that...
    [HarmonyPriority(Priority.Last)]
    private static void CanBeTrashedPostfix(Item __instance, ref bool __result)
    {
        if (ToolIds.IsPaintTool(__instance) || ToolIds.IsRemovedTool(__instance))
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

        if (ToolIds.IsPaintTool(__instance))
        {
            /// What they do instead is in CustomToolMod
            __result = true;
            return CancelUsing(who);
        }

        return true;
    }

    private static bool CancelUsing(Farmer who)
    {
        who.CanMove = true;
        who.UsingTool = false;
        return false;
    }
}
