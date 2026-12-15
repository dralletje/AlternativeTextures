using System;
using AlternativeTextures.Framework.Managers;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures;

/// What every part of the mod shares: IDs, keys and the texture registry. Set up by ModEntry.
static class AlternativeTextures
{
    // Core modData keys
    internal const string TEXTURE_TOKEN_HEADER = "AlternativeTextures/Textures/";
    internal const string DEFAULT_OWNER = "Stardew.Default";

    // Mod ID const
    internal const string MOD_ID = "PeacefulEnd.AlternativeTextures";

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
