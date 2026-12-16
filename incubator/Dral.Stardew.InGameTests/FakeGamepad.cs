using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Dral.Stardew.InGameTests;

/// A controller in port one that isn't there. Only MonoGame's GamePad.GetState is patched, so the game, SMAPI and all mods
/// see it as a real one. GameControl uses this file too.
static class FakeGamepad
{
    static bool patched;

    public static bool Connected { get; private set; }
    public static Buttons Buttons { get; set; }

    /// Up is positive, like on a real one
    public static Vector2 LeftStick { get; set; }

    public static void Connect()
    {
        if (!patched)
        {
            var harmony = new Harmony("Dral.Stardew.InGameTests.FakeGamepad");
            var overloads = typeof(GamePad).GetMethods(AccessTools.all).Where(method => method.Name == nameof(GamePad.GetState) && method.ReturnType == typeof(GamePadState));
            foreach (var method in overloads)
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(FakeGamepad), nameof(GetState)));
            patched = true;
        }
        Connected = true;
        Release();
    }

    public static void Disconnect()
    {
        Connected = false;
        Release();
    }

    public static void Release()
    {
        Buttons = 0;
        LeftStick = Vector2.Zero;
    }

    static bool GetState(object[] __args, ref GamePadState __result)
    {
        if (!Connected)
            return true;
        __result = __args.FirstOrDefault() is null or PlayerIndex.One or 0 ? Current : GamePadState.Default;
        return false;
    }

    static GamePadState Current
    {
        get
        {
            return new(
                new GamePadThumbSticks(LeftStick, Vector2.Zero),
                /// Triggers count as pressed by their value, not by a button flag
                new GamePadTriggers(Buttons.HasFlag(Buttons.LeftTrigger) ? 1 : 0, Buttons.HasFlag(Buttons.RightTrigger) ? 1 : 0),
                new GamePadButtons(Buttons),
                new GamePadDPad(Down(Buttons.DPadUp), Down(Buttons.DPadDown), Down(Buttons.DPadLeft), Down(Buttons.DPadRight))
            );

            static ButtonState Down(Buttons button) => Buttons.HasFlag(button) ? ButtonState.Pressed : ButtonState.Released;
        }
    }
}
