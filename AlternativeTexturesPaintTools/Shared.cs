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
    internal const string TOOL_ID_SPRAY_CAN = "(T)PeacefulEnd.AlternativeTextures_SprayCan";
    internal const string TOOL_ID_CATALOGUE = "(T)PeacefulEnd.AlternativeTextures_Catalogue";

    internal const string SPRAY_CAN_FLAG = "AlternativeTextures.SprayCanFlag";
    internal const string SPRAY_CAN_RADIUS = "AlternativeTextures.SprayCanRadius";
    internal const string ENABLED_SPRAY_CAN_TEXTURES = "Stardew.Default";

    public static bool IsPaintTool(Item? item) =>
        item?.QualifiedItemId
            is TOOL_ID_PAINT_BUCKET
                or TOOL_ID_SCISSORS
                or PAINT_BRUSH_FILLED_ID
                or PAINT_BRUSH_EMPTY_ID
                or TOOL_ID_SPRAY_CAN
                or TOOL_ID_CATALOGUE;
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
