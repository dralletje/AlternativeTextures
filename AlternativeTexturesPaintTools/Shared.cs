using AlternativeTextures;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTexturesPaintTools;

/// The items are made by [CP] Alternative Textures. Their ids are in people's saves, so they stay as they are.
static class ToolIds
{
    internal const string PAINTPAIL = "(F)PeacefulEnd.AlternativeTexturesContentPatcher_PaintPail";
    internal const string PAINT_BRUSH_EMPTY_ID = "(T)PeacefulEnd.AlternativeTextures_PaintBrush";
    internal const string PAINT_BRUSH_FILLED_ID = "(T)PeacefulEnd.AlternativeTextures_PaintBrushFilled";

    internal const string TOOL_ID_PAINT_BUCKET = "(T)PeacefulEnd.AlternativeTextures_PaintBucket";
    internal const string TOOL_ID_SCISSORS = "(T)PeacefulEnd.AlternativeTextures_Scissors";

    public static bool IsPaintTool(Item? item) =>
        item?.QualifiedItemId
            is TOOL_ID_PAINT_BUCKET
                or TOOL_ID_SCISSORS
                or PAINT_BRUSH_FILLED_ID
                or PAINT_BRUSH_EMPTY_ID;

    /// Tools that were for sale once, but never did anything. People can still have them.
    public static bool IsRemovedTool(Item? item) =>
        item?.QualifiedItemId is "(T)PeacefulEnd.AlternativeTextures_SprayCan" or "(T)PeacefulEnd.AlternativeTextures_Catalogue";
}

/// Set up by ModEntry
static class Mod
{
    public static IModHelper Helper = null!;

    /// All this mod knows of Alternative Textures. There once the game has launched.
    public static IAlternativeTexturesApi Skins = null!;
}

public static class Game2
{
    public static readonly State<bool> SnappyMenus = new(Game1.options?.SnappyMenus ?? false);
}
