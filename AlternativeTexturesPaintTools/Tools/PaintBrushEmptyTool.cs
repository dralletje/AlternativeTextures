using System;
using System.Collections.Generic;
using AlternativeTexturesPaintTools.CustomToolMod;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTexturesPaintTools.Tools;

class PaintBrushEmptyTool : ICustomTool
{
    internal const string PAINT_BRUSH_FLAG = "AlternativeTextures.PaintBrushFlag";

    public IDisposable? Start()
    {
        return null;
    }

    public IEnumerator<bool> OnButton(ButtonPressedEventArgs e)
    {
        if (e.Button is SButton.MouseRight)
        {
            var tile = new WorldTile(Game1.currentLocation, e.Cursor.Tile);
            Console.Log($"[MouseRight] Paint Brush");
            DoReadTexture(tile);
            yield return true;
        }
        else if (e.Button.IsUseToolButton())
        {
            var tile = Game1.player.ActiveTargetTile;
            Console.Log($"[IsUseToolButton] Paint Brush");

            var placedObject = Game1.currentLocation.getObjectAtTile(tile.X, tile.Y);
            if (placedObject?.QualifiedItemId == ToolIds.PAINTPAIL)
            {
                Console.Log($"Cleaning empty brush using the PAINTPAIL");
                yield return false;
            }
            else
            {
                Console.Log($"[IsUseToolButton] Getting texture");
                DoReadTexture(tile);
                yield return false;
            }
        }
    }

    ////////////////////////////////////////////

    private static void DoReadTexture(WorldTile tile)
    {
        if (PaintBrushFilledTool.CopyFrom(tile) is { } item)
            Game1.player.Items[Game1.player.CurrentToolIndex] = item;
    }

    ////////////////////////////////////////////

    public static Item CreateItem()
    {
        return ItemRegistry.Create(ToolIds.PAINT_BRUSH_EMPTY_ID);
    }
}
