using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using xTile.Dimensions;

namespace Dral.Stardew.CustomTools;

/// Keeps the game from using the tools itself
static class CustomToolPatches
{
    public static void Apply(Harmony harmony)
    {
        Prefix(typeof(Tool), nameof(Tool.beginUsing), [typeof(GameLocation), typeof(int), typeof(int), typeof(Farmer)], nameof(BeginUsing));
        Prefix(typeof(GameLocation), nameof(GameLocation.checkAction), [typeof(Location), typeof(xTile.Dimensions.Rectangle), typeof(Farmer)], nameof(CheckAction));
        Prefix(typeof(GameLocation), nameof(GameLocation.LowPriorityLeftClick), [typeof(int), typeof(int), typeof(Farmer)], nameof(LeftClick));
        Prefix(typeof(GameLocation), nameof(GameLocation.leftClick), [typeof(int), typeof(int), typeof(Farmer)], nameof(LeftClick));
        Prefix(typeof(Game1), nameof(Game1.drawMouseCursor), [], nameof(DrawMouseCursor));

        void Prefix(Type type, string method, Type[] parameters, string prefix) =>
            harmony.Patch(AccessTools.Method(type, method, parameters), prefix: new HarmonyMethod(typeof(CustomToolPatches), prefix));
    }

    static bool BeginUsing(Tool __instance, ref bool __result, Farmer who)
    {
        if (who != Game1.player || !CustomTools.IsCustom(__instance))
            return true;

        who.CanMove = true;
        who.UsingTool = false;
        __result = true;
        return false;
    }

    static bool CheckAction(GameLocation __instance, ref bool __result, Farmer who)
    {
        if (Game1.didPlayerJustRightClick() || !CustomTools.IsCustom(who.CurrentTool))
            return true;

        var position = Game1.wasMouseVisibleThisFrame
            ? new Vector2(Game1.getOldMouseX() + Game1.viewport.X, Game1.getOldMouseY() + Game1.viewport.Y)
            : Game1.player.GetToolLocation();
        who.CurrentTool.beginUsing(__instance, (int)position.X, (int)position.Y, who);
        __result = false;
        return false;
    }

    static bool LeftClick(ref bool __result, Farmer who)
    {
        if (!CustomTools.IsCustom(who.CurrentTool))
            return true;
        __result = false;
        return false;
    }

    static bool DrawMouseCursor() => !IsCursorInWorld || CustomTools.Current?.DrawMouseCursor(Game1.spriteBatch) is not true;

    static bool IsCursorInWorld =>
        Game1.activeClickableMenu is null
        && Game1.currentMinigame is null
        && !Game1.showingEndOfNightStuff
        && (!Game1.options.gamepadControls || Game1.lastCursorMotionWasMouse);
}
