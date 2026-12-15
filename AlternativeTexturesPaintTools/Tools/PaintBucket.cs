using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.UI;
using AlternativeTexturesPaintTools.CustomToolMod;
using DralGeometry;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTexturesPaintTools.Tools;

class PaintBucketTool(IModHelper Helper) : ICustomTool
{
    public IDisposable? Start()
    {
        return null;
    }

    public IEnumerator<bool> OnButton(ButtonPressedEventArgs e)
    {
        if (e.Button.IsUseToolButton())
        {
            Helper.Input.Suppress(e.Button);
            OnUse();
            yield return false;
        }
    }

    private void OnUse()
    {
        var tile = Game1.player.ActiveTargetTile;
        var objects = tile.GetWorldObjects().ToList();

        /// If you stand before a wall with something on it and you try to use this,
        /// it will only find the wall, not the item.
        /// So a small fix to check on tile above if standing in front of a wall:
        if (objects.Count > 0 && objects.All(x => x is WorldObject.Wallpaper))
        {
            objects = [.. (tile with { Y = tile.Y - 1 }).GetWorldObjects()];
        }

        foreach (var thing in objects)
        {
            if (Mod.Skins.GetKind(thing) is not { } kind)
                continue;

            var options = thing.LookOptions.ToList();
            if (options.Count <= 1)
            {
                Game1.addHUDMessage(new HUDMessage($"No alternative textures found for {kind[(kind.IndexOf('_') + 1)..]}"));
                return;
            }

            var current = options.FindIndex(option => option.Look == thing.CurrentLook);
            var gridMenu = new GridMenu(
                [.. options.Select(option => (GridMenu.Item)new LookMenuItem(thing, option))],
                GridSizeFor(thing, options[Math.Max(current, 0)]),
                uiTitle: Helper.Translation.Get("tools.name.paint_bucket"),
                onPress: item =>
                {
                    if (item is LookMenuItem chosen)
                        chosen.Thing.Apply(chosen.Option.Look);
                }
            );

            Game1.activeClickableMenu = gridMenu;
            if (current >= 0)
                gridMenu.ScrollTo(current);
            return;
        }
    }

    static GridSize GridSizeFor(WorldObject thing, LookOption current) =>
        thing switch
        {
            WorldObject.Object(Furniture) => current.PreviewOn(thing)?.Height switch
            {
                >= 64 => new(rows: 2, columns: 6),
                >= 32 => new(rows: 3, columns: 6),
                _ => new(rows: 4, columns: 6),
            },
            WorldObject.Object => current.PreviewOn(thing)?.Height switch
            {
                > 16 => new(rows: 3, columns: 6),
                _ => new(rows: 4, columns: 6),
            },
            WorldObject.TerrainFeature(Tree) => new(rows: 2, columns: 6),
            WorldObject.TerrainFeature(FruitTree) => new(rows: 1, columns: 3),
            WorldObject.TerrainFeature(HoeDirt) => new(rows: 4, columns: 1),
            WorldObject.TerrainFeature(GiantCrop) => new(rows: 2, columns: 3),
            WorldObject.TerrainFeature(Grass or Bush) => new(rows: 6, columns: 4),
            WorldObject.Building or WorldObject.Mailbox => new(rows: 2, columns: 3),
            WorldObject.Floor => new(rows: 3, columns: 4),
            WorldObject.Wallpaper => new(rows: 2, columns: 6),
            _ => new(rows: 4, columns: 6),
        };

    ////////////////////////////////////////////

    public static Item CreateItem()
    {
        return ItemRegistry.Create(ToolIds.TOOL_ID_PAINT_BUCKET);
    }
}
