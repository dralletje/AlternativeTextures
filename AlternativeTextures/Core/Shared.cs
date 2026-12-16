using System;
using AlternativeTextures.Framework.Managers;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures;

/// What every part of the mod shares: IDs, keys and the texture registry. Set up by ModEntry.
static class AlternativeTextures
{
    /// What the paths of our textures start with
    internal const string TEXTURE_TOKEN_HEADER = "AlternativeTextures/Textures/";
    internal const string DEFAULT_OWNER = "Stardew.Default";

    internal const string MOD_ID = "PeacefulEnd.AlternativeTextures";

    /// The registry of every texture the content packs provide
    internal static TextureManager textureManager = null!;
}

static class Monitor
{
    public static IMonitor? monitor;

    public static void Log(string message, LogLevel loglevel = LogLevel.Trace)
    {
        if (monitor is null)
            Console.WriteLine(message);
        else
            monitor.Log(message, loglevel);
    }

    public static void LogOnce(string message, LogLevel loglevel = LogLevel.Trace)
    {
        if (monitor is null)
            Console.WriteLine(message);
        else
            monitor.LogOnce(message, loglevel);
    }
}

static class ModHelper
{
    public static IModHelper shared = null!;
}
