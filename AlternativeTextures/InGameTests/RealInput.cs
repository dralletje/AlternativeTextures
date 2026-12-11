#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using StardewValley;

namespace AlternativeTextures.InGameTests;

/// Real mouse input through X (xdotool), so a test goes through SDL, the game's input handling and SMAPI
/// exactly like a player's clicks. Only on Linux with xdotool, which the container (InGameContainer) has.
static class RealInput
{
    public static bool Available =>
        OperatingSystem.IsLinux()
        && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))
        && File.Exists("/usr/bin/xdotool");

    static void Xdotool(params string[] args)
    {
        var info = new ProcessStartInfo("xdotool") { UseShellExecute = false, RedirectStandardError = true };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new TestFailedException("Couldn't start xdotool");
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit(5000);
        if (process.ExitCode != 0)
            throw new TestFailedException($"xdotool {string.Join(' ', args)} failed: {error}");
    }

    /// The game ignores input while its window doesn't have focus, and there's no window manager to give it
    public static void FocusGameWindow() => Xdotool("search", "--name", "Stardew Valley", "windowfocus");

    /// Window pixel of a world position (in world pixels): what the mouse has to point at
    public static Point ScreenOfWorld(Vector2 world)
    {
        var local = Game1.GlobalToLocal(Game1.viewport, world);
        return new((int)(local.X * Game1.options.zoomLevel), (int)(local.Y * Game1.options.zoomLevel));
    }

    /// Window pixel of a point in UI coordinates (menus)
    public static Point ScreenOfUi(Point ui) => new((int)(ui.X * Game1.options.uiScale), (int)(ui.Y * Game1.options.uiScale));

    /// Move the mouse there, let it hover for a moment, and click. The button stays down for a few ticks:
    /// the game reads the mouse state once per frame, so a click within one frame would be missed.
    public static IEnumerable<Wait> Click(Point screen, int hoverTicks = 10)
    {
        Xdotool("mousemove", screen.X.ToString(), screen.Y.ToString());
        yield return Wait.Ticks(hoverTicks);
        Xdotool("mousedown", "1");
        yield return Wait.Ticks(4);
        Xdotool("mouseup", "1");
        yield return Wait.Ticks(4);
    }
}
#endif
