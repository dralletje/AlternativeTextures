using System;
using AlternativeTextures.Framework.Managers;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures;

/// What every part of the mod shares: IDs, keys and the texture registry. Set up by ModEntry.
static class AlternativeTextures
{
    internal const string PAINTPAIL = "(F)PeacefulEnd.AlternativeTexturesContentPatcher_PaintPail";
    internal const string PAINT_BRUSH_EMPTY_ID = "(T)PeacefulEnd.AlternativeTextures_PaintBrush";
    internal const string PAINT_BRUSH_FILLED_ID = "(T)PeacefulEnd.AlternativeTextures_PaintBrushFilled";

    internal const string TOOL_ID_PAINT_BUCKET = $"(T)PeacefulEnd.AlternativeTextures_PaintBucket";
    internal const string TOOL_ID_SCISSORS = $"(T)PeacefulEnd.AlternativeTextures_Scissors";
    internal const string TOOL_ID_SPRAY_CAN = $"(T)PeacefulEnd.AlternativeTextures_SprayCan";
    internal const string TOOL_ID_CATALOGUE = $"(T)PeacefulEnd.AlternativeTextures_Catalogue";

    // Core modData keys
    internal const string TEXTURE_TOKEN_HEADER = "AlternativeTextures/Textures/";
    internal const string DEFAULT_OWNER = "Stardew.Default";
    internal const string ENABLED_SPRAY_CAN_TEXTURES = "Stardew.Default";

    // Tool related keys
    internal const string SPRAY_CAN_FLAG = "AlternativeTextures.SprayCanFlag";
    internal const string SPRAY_CAN_RADIUS = "AlternativeTextures.SprayCanRadius";

    // Mod ID const
    internal const string MOD_ID = "PeacefulEnd.AlternativeTextures";

    internal static readonly ModConfigStub modConfig = new();

    /// The registry of every texture the content packs provide
    internal static TextureManager textureManager = null!;
}

static class Monitor
{
    public static IMonitor? monitor;

    public static void Log(string message, LogLevel loglevel = LogLevel.Trace)
    {
        if (monitor is { } actual)
        {
            actual.Log(message, loglevel);
        }
        else
        {
            Console.WriteLine(message);
        }
    }

    public static void LogOnce(string message, LogLevel loglevel = LogLevel.Trace)
    {
        if (monitor is { } actual)
        {
            actual.LogOnce(message, loglevel);
        }
        else
        {
            Console.WriteLine(message);
        }
    }
}

static class ModHelper
{
    public static IModHelper shared = null!;
}

public static class Game2
{
    public static readonly State<bool> SnappyMenus = new(Game1.options?.SnappyMenus ?? false);
}

class ModConfigStub
{
    public bool IsTextureVariationDisabled(string identifier, int variant) => false;
}
