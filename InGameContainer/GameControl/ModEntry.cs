using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace GameControl;

/// Lets an outside program play the game with a controller only. It talks to us through files in GAMECONTROL_DIR:
///   request.json       written by the program: { "id": 1, "kind": "state" | "screenshot" | "press" | "stick" | "wait" | "quit", ... }
///   response-<id>.json written by us when the request is done: the game state afterwards (and "screenshot": a png path)
/// One request at a time. Between requests the clock stands still, so the time the program takes to think doesn't matter.
/// GAMECONTROL_SAVE (optional): load this save from the title screen first.
public class ModEntry : Mod
{
    string dir = "";
    string? saveToLoad;
    int ticksAtTitle;
    IEnumerator<int>? running;
    JObject? runningRequest;
    int waitTicks;

    public override void Entry(IModHelper helper)
    {
        dir = Environment.GetEnvironmentVariable("GAMECONTROL_DIR") ?? "";
        if (dir == "")
            return;
        Directory.CreateDirectory(dir);
        saveToLoad = Environment.GetEnvironmentVariable("GAMECONTROL_SAVE");
        Gamepad.Install(ModManifest.UniqueID);

        helper.Events.GameLoop.UpdateTicking += (_, _) =>
        {
            /// Stop the clock while nobody is pressing anything
            if (running is null && Context.IsWorldReady)
                Game1.gameTimeInterval = 0;
        };
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        Monitor.Log($"Waiting for requests in {dir}", LogLevel.Alert);
    }

    void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (saveToLoad is not null && Game1.activeClickableMenu is TitleMenu && TitleMenu.subMenu is null && ++ticksAtTitle > 30)
        {
            /// Same as LoadGameMenu.SaveFileSlot.Activate
            SaveGame.Load(saveToLoad);
            Game1.exitActiveMenu();
            saveToLoad = null;
        }

        if (running is not null)
        {
            if (waitTicks > 0 && --waitTicks > 0)
                return;
            try
            {
                if (running.MoveNext())
                {
                    waitTicks = running.Current;
                    return;
                }
                Respond(runningRequest!, null);
            }
            catch (Exception error)
            {
                Respond(runningRequest!, error.Message);
            }
            running = null;
            runningRequest = null;
            Gamepad.Release();
            return;
        }

        var path = Path.Combine(dir, "request.json");
        if (!File.Exists(path))
            return;
        JObject request;
        try
        {
            request = JObject.Parse(File.ReadAllText(path));
            File.Delete(path);
        }
        catch (Exception error)
        {
            Monitor.Log($"Bad request: {error.Message}", LogLevel.Warn);
            File.Delete(path);
            return;
        }
        Monitor.Log($"Request: {request.ToString(Formatting.None)}", LogLevel.Info);
        runningRequest = request;
        running = Run(request);
        waitTicks = 0;
    }

    /// The steps of a request; each yield is how many ticks to wait before the next step
    IEnumerator<int> Run(JObject request)
    {
        var kind = (string?)request["kind"];
        switch (kind)
        {
            case "state":
                break;

            case "screenshot":
                Screenshot(Path.Combine(dir, $"screenshot-{(int?)request["id"]}.png"));
                break;

            case "press":
            {
                var button = ParseButton((string?)request["button"] ?? throw new Exception("press needs a button"));
                var times = Math.Clamp((int?)request["times"] ?? 1, 1, 30);
                for (var i = 0; i < times; i++)
                {
                    Gamepad.Buttons |= button;
                    yield return 4;
                    Gamepad.Buttons &= ~button;
                    yield return 10;
                }
                yield return 15;
                break;
            }

            case "stick":
            {
                var direction = ParseDirection((string?)request["direction"] ?? throw new Exception("stick needs a direction"));
                var ms = Math.Clamp((int?)request["ms"] ?? 300, 16, 5000);
                Gamepad.LeftStick = direction;
                yield return Math.Max(1, ms * 60 / 1000);
                Gamepad.LeftStick = Vector2.Zero;
                yield return 10;
                break;
            }

            /// For debugging the harness, not offered to agents (game-mcp.py has no tool for it)
            case "debug-warp":
                Game1.warpFarmer((string?)request["location"] ?? "Farm", (int?)request["x"] ?? 0, (int?)request["y"] ?? 0, (int?)request["facing"] ?? 2);
                yield return 90;
                break;

            case "wait":
                yield return Math.Clamp(((int?)request["ms"] ?? 500) * 60 / 1000, 1, 600);
                break;

            case "quit":
                Respond(request, null);
                Game1.quit = true;
                Environment.Exit(0);
                break;

            default:
                throw new Exception($"Unknown kind '{kind}'");
        }
    }

    void Respond(JObject request, string? error)
    {
        var id = (int?)request["id"] ?? 0;
        var response = new JObject { ["id"] = id, ["state"] = JToken.FromObject(State()) };
        if (error is not null)
            response["error"] = error;
        if ((string?)request["kind"] == "screenshot")
            response["screenshot"] = Path.Combine(dir, $"screenshot-{id}.png");
        var path = Path.Combine(dir, $"response-{id}.json");
        File.WriteAllText(path + ".tmp", response.ToString());
        File.Move(path + ".tmp", path, overwrite: true);
    }

    static Buttons ParseButton(string name) =>
        name.ToLowerInvariant() switch
        {
            "a" => Buttons.A,
            "b" => Buttons.B,
            "x" => Buttons.X,
            "y" => Buttons.Y,
            "lb" => Buttons.LeftShoulder,
            "rb" => Buttons.RightShoulder,
            "lt" => Buttons.LeftTrigger,
            "rt" => Buttons.RightTrigger,
            "start" => Buttons.Start,
            "back" => Buttons.Back,
            "up" or "dpad_up" => Buttons.DPadUp,
            "down" or "dpad_down" => Buttons.DPadDown,
            "left" or "dpad_left" => Buttons.DPadLeft,
            "right" or "dpad_right" => Buttons.DPadRight,
            _ => throw new Exception($"Unknown button '{name}'"),
        };

    /// Stick directions; y is up, like a real stick
    static Vector2 ParseDirection(string name)
    {
        var d = name.ToLowerInvariant().Replace("_", "-") switch
        {
            "up" => new Vector2(0, 1),
            "down" => new Vector2(0, -1),
            "left" => new Vector2(-1, 0),
            "right" => new Vector2(1, 0),
            "up-left" => new Vector2(-1, 1),
            "up-right" => new Vector2(1, 1),
            "down-left" => new Vector2(-1, -1),
            "down-right" => new Vector2(1, -1),
            _ => throw new Exception($"Unknown direction '{name}'"),
        };
        d.Normalize();
        return d;
    }

    /// The whole screen as the player sees it (ffmpeg grabs the X display; the container has both)
    static void Screenshot(string path)
    {
        var info = new ProcessStartInfo("ffmpeg") { UseShellExecute = false, RedirectStandardError = true };
        foreach (var arg in new[] { "-loglevel", "error", "-y", "-f", "x11grab", "-video_size", $"{Game1.graphics.PreferredBackBufferWidth}x{Game1.graphics.PreferredBackBufferHeight}", "-i", Environment.GetEnvironmentVariable("DISPLAY") ?? ":0", "-frames:v", "1", "-vf", "scale=1024:-1", path })
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new Exception("Couldn't start ffmpeg");
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit(10000);
        if (process.ExitCode != 0)
            throw new Exception($"Screenshot failed: {error}");
    }

    static string Facing(int direction) => direction switch { 0 => "up", 1 => "right", 2 => "down", 3 => "left", _ => "?" };

    /// What an agent needs to know, as plain data
    static object State()
    {
        if (!Context.IsWorldReady)
            return new { loading = true, menu = Game1.activeClickableMenu?.GetType().Name };

        var player = Game1.player;
        var location = Game1.currentLocation;
        var front = player.GetToolLocation() / Game1.tileSize;
        var frontTile = new Vector2((int)front.X, (int)front.Y);

        return new
        {
            location = location.NameOrUniqueName,
            mapSize = new { width = location.Map.Layers[0].LayerWidth, height = location.Map.Layers[0].LayerHeight },
            player = new { x = player.TilePoint.X, y = player.TilePoint.Y, facing = Facing(player.FacingDirection), canMove = Context.IsPlayerFree },
            inFront = new
            {
                x = (int)frontTile.X,
                y = (int)frontTile.Y,
                building = location.getBuildingAt(frontTile)?.buildingType.Value,
                obj = location.getObjectAtTile((int)frontTile.X, (int)frontTile.Y)?.DisplayName,
                passable = location.isTilePassable(frontTile),
            },
            time = Game1.timeOfDay,
            controllerMode = Game1.options.gamepadControls,
            /// When the game thinks the mouse is visible, tools aim at the cursor instead of the tile in front
            mouse = new
            {
                visible = Game1.wasMouseVisibleThisFrame,
                tileX = (int)(Game1.currentCursorTile.X),
                tileY = (int)(Game1.currentCursorTile.Y),
                screenX = Game1.getMouseX(),
                screenY = Game1.getMouseY(),
                overHud = Game1.onScreenMenus.Where(m => m.isWithinBounds(Game1.getMouseX(), Game1.getMouseY())).Select(m => m.GetType().Name),
            },
            selectedSlot = player.CurrentToolIndex,
            holding = player.CurrentItem?.DisplayName,
            toolbar = Enumerable.Range(0, 12).Select(i => new { slot = i, item = player.Items.ElementAtOrDefault(i)?.DisplayName }).Where(s => s.item is not null),
            menu = Menu(),
            exits = location.warps.Select(w => new { to = w.TargetName, x = w.X, y = w.Y }),
            doors = location.doors.Pairs.Select(pair => new { to = pair.Value, x = pair.Key.X, y = pair.Key.Y }),
            buildings = location.buildings.Select(b => new
            {
                type = b.buildingType.Value,
                x = b.tileX.Value,
                y = b.tileY.Value,
                width = b.tilesWide.Value,
                height = b.tilesHigh.Value,
                door = b.humanDoor.Value.X >= 0 ? new { x = b.tileX.Value + b.humanDoor.Value.X, y = b.tileY.Value + b.humanDoor.Value.Y } : null,
                texture = b.modData.Pairs.Where(p => p.Key.Contains("AlternativeTexture")).ToDictionary(p => p.Key, p => p.Value),
            }),
            messages = Game1.hudMessages.Select(m => m.message),
        };
    }

    static object? Menu()
    {
        var menu = Game1.activeClickableMenu;
        if (menu is null)
            return null;
        if (menu is DialogueBox dialogue)
            return new { type = "Dialogue", text = dialogue.getCurrentString() };

        /// Alternative Textures' grid menu (paint bucket and friends), read by name: we don't reference that mod
        var type = menu.GetType();
        if (type.Name == "GridMenu")
        {
            var items = ((IEnumerable?)type.GetProperty("Items", AccessTools.all)?.GetValue(menu))?.Cast<object>().ToList() ?? [];
            var focused = type.GetProperty("FocusedItem", AccessTools.all)?.GetValue(menu);
            string? Name(object item) => item.GetType().GetProperty("DisplayName")?.GetValue(item) as string;
            return new
            {
                type = "GridMenu",
                items = items.Select((item, index) => new { index, name = Name(item) }),
                focusedIndex = focused is null ? (int?)null : items.IndexOf(focused),
                focus = type.GetProperty("CurrentFocus", AccessTools.all)?.GetValue(menu)?.ToString(),
            };
        }
        return new { type = type.Name };
    }
}

/// The controller in port one: patches MonoGame's GamePad.GetState, so the game and every mod see it as real
static class Gamepad
{
    public static Buttons Buttons;
    public static Vector2 LeftStick;

    public static void Install(string id)
    {
        var harmony = new Harmony(id);
        foreach (var method in typeof(GamePad).GetMethods(AccessTools.all).Where(m => m.Name == nameof(GamePad.GetState) && m.ReturnType == typeof(GamePadState)))
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(Gamepad), nameof(Prefix)));
    }

    public static void Release()
    {
        Buttons = 0;
        LeftStick = Vector2.Zero;
    }

    static bool Prefix(object[] __args, ref GamePadState __result)
    {
        var index = __args.Length > 0 ? __args[0] : null;
        if (index is PlayerIndex player && player != PlayerIndex.One || index is int number && number != 0)
        {
            __result = GamePadState.Default;
            return false;
        }
        static ButtonState Down(bool down) => down ? ButtonState.Pressed : ButtonState.Released;
        __result = new GamePadState(
            new GamePadThumbSticks(LeftStick, Vector2.Zero),
            new GamePadTriggers(Buttons.HasFlag(Buttons.LeftTrigger) ? 1 : 0, Buttons.HasFlag(Buttons.RightTrigger) ? 1 : 0),
            new GamePadButtons(Buttons),
            new GamePadDPad(Down(Buttons.HasFlag(Buttons.DPadUp)), Down(Buttons.HasFlag(Buttons.DPadDown)), Down(Buttons.HasFlag(Buttons.DPadLeft)), Down(Buttons.HasFlag(Buttons.DPadRight)))
        );
        return false;
    }
}
