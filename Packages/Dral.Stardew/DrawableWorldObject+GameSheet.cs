using System.Linq;
using Dral.Sprites;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.WildTrees;
using StardewValley.Locations;

namespace Dral.Stardew;

/// The textures the game itself uses for things
public static class DrawableWorldObject_GameSheet
{
    extension(DrawableWorldObject drawable)
    {
        /// The game's own sheet for this, at a location (its season matters), or null when the game has none.
        public Sheet? GameSheet(GameLocation? location) =>
            drawable switch
            {
                DrawableWorldObject.Tree tree => StardewValley.TerrainFeatures.Tree.TryGetData(tree.Type, out var data)
                && TreeTexture(data, location) is { } texture
                    ? new(Game1.content.Load<Texture2D>(texture))
                    : null,

                DrawableWorldObject.Flooring flooring => StardewValley.TerrainFeatures.Flooring.TryGetData(flooring.Id, out var data)
                    ? data.WinterTexture is not null && location is not null && !location.isGreenhouse.Value && location.IsWinterHere()
                        ? new(Game1.content.Load<Texture2D>(data.WinterTexture), data.WinterCorner)
                        : new(Game1.content.Load<Texture2D>(data.Texture), data.Corner)
                    : null,

                DrawableWorldObject.Bush bush => BushSheet(bush, location),

                DrawableWorldObject.FruitTree tree => StardewValley.TerrainFeatures.FruitTree.TryGetData(tree.Id, out var data)
                    ? new(Game1.content.Load<Texture2D>(data.Texture ?? "TileSheets\\fruitTrees"), new(0, data.TextureSpriteRow * 80))
                    : new(Game1.content.Load<Texture2D>("TileSheets\\fruitTrees")),

                DrawableWorldObject.Grass grass => new(
                    Game1.content.Load<Texture2D>("TerrainFeatures\\grass"),
                    new(0, GrassRow(grass.Type, location) * 20)
                ),

                DrawableWorldObject.Crop crop => Crop.TryGetData(crop.SeedId, out var data) ? CropSheet(data, location) : null,
            };

        /// Drawn with this sheet, for example an alternative texture
        public ISprite Sprite(Sheet sheet) =>
            drawable.Sprite(
                sheet,
                source => source switch
                {
                    SheetSource.Cursors_1_6 => Game1.mouseCursors_1_6,
                    SheetSource.Shadow => Game1.shadowTexture,
                    SheetSource.Crops => Game1.cropSpriteSheet,
                    _ => Game1.mouseCursors,
                }
            );
    }

    static Season SeasonAt(GameLocation? location) => location?.GetSeason() ?? Game1.season;

    static Sheet BushSheet(DrawableWorldObject.Bush bush, GameLocation? location)
    {
        /// Medium bushes always notice the seasons
        var season = bush.Sheltered && bush.Size is not BushSize.Medium ? Season.Spring : SeasonAt(location);
        var column = (int)season;
        var isWarm = season is Season.Spring or Season.Summer;
        return new(
            Game1.content.Load<Texture2D>("TileSheets\\bushes"),
            bush.Size switch
            {
                BushSize.Small => new(column * 32, 224),
                BushSize.Medium when bush.Town => new(column * 32, 96),
                /// Two seasons to a row
                BushSize.Medium => new(column % 2 * 64, column / 2 * 48),
                BushSize.Large when bush.Town && isWarm => new(48, 176),
                BushSize.Large => season switch
                {
                    Season.Fall => new(48, 128),
                    Season.Winter => new(0, 176),
                    _ => new(0, 128),
                },
                BushSize.Tea => new(column % 2 * 64, 256 + (column / 2 * 32)),
                _ => new(0, 320),
            }
        );
    }

    static int GrassRow(int type, GameLocation? location)
    {
        var season = SeasonAt(location);
        /// Indoors, grass doesn't notice winter
        var isWinterIndoors = season is Season.Winter && location?.IsOutdoors is not true;
        return type switch
        {
            1 => isWinterIndoors ? 0 : season is Season.Winter ? 4 : (int)season,
            7 => isWinterIndoors ? 8 : 8 + (int)season,
            _ => type + 1,
        };
    }

    static Sheet CropSheet(StardewValley.GameData.Crops.CropData data, GameLocation? location)
    {
        var index = data.SpriteIndex;
        /// Fiber has a row for each season it looks different in
        if (data.HarvestItemId is "771" or "(O)771")
            index += SeasonAt(location) switch
            {
                Season.Fall => 1,
                Season.Winter => 2,
                _ => 0,
            };
        return new(
            data.GetCustomTextureName("TileSheets\\crops") is { } texture ? Game1.content.Load<Texture2D>(texture) : Game1.cropSpriteSheet,
            new(index % 2 * 128, index / 2 * 32)
        );
    }

    /// The same choice as Tree.ChooseTexture, which is protected, and which mods patch
    static string? TreeTexture(WildTreeData data, GameLocation? location)
    {
        if (data.Textures is not { Count: > 0 } textures)
            return null;
        if (location is null)
            return textures[0].Texture;
        /// To a tree, it's always spring in the desert and the mines
        var season = location is Desert or MineShaft ? Season.Spring : location.GetSeason();
        return (
            textures.FirstOrDefault(texture =>
                location.IsGreenhouse && texture.Season.HasValue
                    ? texture.Season is Season.Spring
                    : (texture.Season is null || texture.Season == season)
                        && (texture.Condition is null || GameStateQuery.CheckConditions(texture.Condition, location))
            ) ?? textures[0]
        ).Texture;
    }
}
