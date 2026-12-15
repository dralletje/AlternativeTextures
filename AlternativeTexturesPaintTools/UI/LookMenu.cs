using System;
using System.Linq;
using DralGeometry;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTexturesPaintTools.UI;

/// The menu to choose a look for one thing from
static class LookMenu
{
    /// Says so when there's nothing to choose. `name` is what to call the thing then.
    public static void Open(WorldObject thing, string name, string title)
    {
        var options = thing.LookOptions.ToList();
        if (options.Count <= 1)
        {
            Game1.addHUDMessage(new HUDMessage($"No alternative textures found for {name}"));
            return;
        }

        var current = options.FindIndex(option => option.Look == thing.CurrentLook);
        var gridMenu = new GridMenu(
            [.. options.Select(option => (GridMenu.Item)new LookMenuItem(thing, option)), .. thing.CanUnchoose ? (GridMenu.Item[])[new NoChoiceMenuItem()] : []],
            GridSizeFor(thing, options[Math.Max(current, 0)]),
            uiTitle: title,
            onPress: item =>
            {
                if (item is LookMenuItem chosen)
                    chosen.Thing.Apply(chosen.Option.Look);
                else if (item is NoChoiceMenuItem)
                    thing.Unchoose();
            }
        );

        Game1.activeClickableMenu = gridMenu;
        if (current >= 0)
            gridMenu.ScrollTo(current);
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
            WorldObject.Creature => new(rows: 2, columns: 4),
            WorldObject.Floor => new(rows: 3, columns: 4),
            WorldObject.Wallpaper => new(rows: 2, columns: 6),
            _ => new(rows: 4, columns: 6),
        };
}
