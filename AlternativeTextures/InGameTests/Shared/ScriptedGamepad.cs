#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace AlternativeTextures.InGameTests;

/// A controller the test holds: patches MonoGame's GamePad.GetState, so the game, SMAPI and our mod all see
/// it like a real controller in port one. Everything above MonoGame is real, which makes the tests that use it
/// controller-only, end to end. Works anywhere, no X or container needed.
static class ScriptedGamepad
{
    static readonly Harmony harmony = new("PeacefulEnd.AlternativeTextures.InGameTests.Gamepad");
    static bool patched;

    static Buttons buttons;
    static Vector2 leftStick;

    /// Plug the controller in for this test: it's unplugged again when the test ends
    public static void Connect(TestContext ctx)
    {
        if (!patched)
        {
            var overloads = typeof(GamePad)
                .GetMethods(AccessTools.all)
                .Where(method => method.Name == nameof(GamePad.GetState) && method.ReturnType == typeof(GamePadState));
            foreach (var method in overloads)
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(ScriptedGamepad), nameof(GetStatePrefix)));
            patched = true;
        }
        Connected = true;
        Release();
        ctx.Defer(Unplug);
    }

    static void Unplug()
    {
        Connected = false;
        Release();
    }

    /// The game notices a bit later, and then turns controller mode off. Without waiting for that, it does so in the next test.
    public static IEnumerable<Wait> Disconnect()
    {
        Unplug();
        yield return Wait.Until(() => !Game1.options.gamepadControls, "the game to notice that the controller is gone");
        /// It also pauses, in case you need to find your controller
        if (Game1.activeClickableMenu is StardewValley.Menus.GameMenu)
            Game1.exitActiveMenu();
    }

    public static bool Connected { get; private set; }

    static bool GetStatePrefix(object[] __args, ref GamePadState __result)
    {
        if (!Connected)
            return true;
        /// Only port one; other ports stay unplugged
        var index = __args.Length > 0 ? __args[0] : null;
        if (index is PlayerIndex player && player != PlayerIndex.One || index is int number && number != 0)
        {
            __result = GamePadState.Default;
            return false;
        }
        __result = CurrentState();
        return false;
    }

    static GamePadState CurrentState()
    {
        static ButtonState Down(bool down) => down ? ButtonState.Pressed : ButtonState.Released;
        return new GamePadState(
            new GamePadThumbSticks(leftStick, Vector2.Zero),
            /// Triggers count as pressed by their value, not by a button flag
            new GamePadTriggers(buttons.HasFlag(Buttons.LeftTrigger) ? 1 : 0, buttons.HasFlag(Buttons.RightTrigger) ? 1 : 0),
            new GamePadButtons(buttons),
            new GamePadDPad(
                Down(buttons.HasFlag(Buttons.DPadUp)),
                Down(buttons.HasFlag(Buttons.DPadDown)),
                Down(buttons.HasFlag(Buttons.DPadLeft)),
                Down(buttons.HasFlag(Buttons.DPadRight))
            )
        );
    }

    public static void Release()
    {
        buttons = 0;
        leftStick = Vector2.Zero;
    }

    /// Press and release a button. Held for a few ticks: the game compares this frame's state with the last one's.
    public static IEnumerable<Wait> Press(Buttons button, int afterTicks = 8)
    {
        buttons |= button;
        yield return Wait.Ticks(4);
        buttons &= ~button;
        yield return Wait.Ticks(afterTicks);
    }

    /// Hold the left stick (x right, y UP, like a real stick) until the condition holds
    public static IEnumerable<Wait> HoldStick(Vector2 direction, Func<bool> until, string what, int timeoutTicks = 600)
    {
        leftStick = direction;
        try
        {
            yield return Wait.Until(until, what, timeoutTicks);
        }
        finally
        {
            leftStick = Vector2.Zero;
        }
    }

    /// Walk to a tile with only the stick, following the game's own pathfinder (we only read the map; every step
    /// is the stick). Steers toward the centre of each tile on the way, so the farmer doesn't clip corners.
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
                leftStick = direction();
                yield return Wait.Ticks(1);
            }
            throw new TestFailedException($"Timed out: {what} (farmer at {Game1.player.TilePoint})");
        }
        finally
        {
            leftStick = Vector2.Zero;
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
#endif
