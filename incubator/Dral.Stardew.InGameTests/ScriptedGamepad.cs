using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace Dral.Stardew.InGameTests;

/// A controller the test holds, see FakeGamepad
public static class ScriptedGamepad
{
    /// Plug the controller in for this test: it's unplugged again when the test ends
    public static void Connect(TestContext ctx)
    {
        FakeGamepad.Connect();
        ctx.Defer(FakeGamepad.Disconnect);
    }

    /// The game notices a bit later, and then turns controller mode off. Without waiting for that, it does so in the next test.
    public static IEnumerable<Wait> Disconnect()
    {
        FakeGamepad.Disconnect();
        yield return Wait.Until(() => !Game1.options.gamepadControls, "the game to notice that the controller is gone");
        /// It also pauses, in case you need to find your controller
        if (Game1.activeClickableMenu is StardewValley.Menus.GameMenu)
            Game1.exitActiveMenu();
    }

    /// Press and release a button. Held for a few ticks: the game compares this frame's state with the last one's.
    public static IEnumerable<Wait> Press(Buttons button, int afterTicks = 8)
    {
        FakeGamepad.Buttons |= button;
        yield return Wait.Ticks(4);
        FakeGamepad.Buttons &= ~button;
        yield return Wait.Ticks(afterTicks);
    }

    /// Hold the left stick (x right, y UP, like a real stick) until the condition holds
    public static IEnumerable<Wait> HoldStick(Vector2 direction, Func<bool> until, string what, int timeoutTicks = 600)
    {
        FakeGamepad.LeftStick = direction;
        try
        {
            yield return Wait.Until(until, what, timeoutTicks);
        }
        finally
        {
            FakeGamepad.LeftStick = Vector2.Zero;
        }
    }

    /// With only the stick, along the route of the game's own pathfinder, through the middle of each tile
    public static IEnumerable<Wait> WalkTo(TestContext ctx, Point target, string what)
    {
        var location = Game1.currentLocation;
        var path =
            StardewValley.Pathfinding.PathFindController.findPath(
                Game1.player.TilePoint,
                target,
                StardewValley.Pathfinding.PathFindController.isAtEndPoint,
                location,
                Game1.player,
                10000
            ) ?? throw new TestFailedException($"No path from {Game1.player.TilePoint} to {target} in {location.NameOrUniqueName} ({what})");
        ctx.Note($"Walking {path.Count} tiles to {what}");

        foreach (var tile in path)
        {
            var centre = new Vector2((tile.X * Game1.tileSize) + (Game1.tileSize / 2), (tile.Y * Game1.tileSize) + (Game1.tileSize / 2));
            /// Another location (we walked through a door): this path is done
            if (Game1.currentLocation != location)
                yield break;
            foreach (var wait in HoldStick(
                () => StickToward(centre),
                () => Game1.currentLocation != location || Vector2.Distance(Game1.player.StandingPixel.ToVector2(), centre) < 12,
                $"walk to {tile} on the way to {what}"
            ))
                yield return wait;
        }
    }

    /// Like HoldStick, but the direction is recomputed every tick
    static IEnumerable<Wait> HoldStick(Func<Vector2> direction, Func<bool> until, string what, int timeoutTicks = 300)
    {
        try
        {
            for (var tick = 0; tick < timeoutTicks; tick++)
            {
                if (until())
                    yield break;
                FakeGamepad.LeftStick = direction();
                yield return Wait.Ticks(1);
            }
            throw new TestFailedException($"Timed out: {what} (farmer at {Game1.player.TilePoint})");
        }
        finally
        {
            FakeGamepad.LeftStick = Vector2.Zero;
        }
    }

    static Vector2 StickToward(Vector2 pixel)
    {
        var delta = pixel - Game1.player.StandingPixel.ToVector2();
        if (delta.LengthSquared() < 1)
            return Vector2.Zero;
        delta.Normalize();
        /// Screen y goes down, a stick's y goes up
        return new Vector2(delta.X, -delta.Y);
    }
}
