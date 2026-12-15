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
            };

        /// Drawn with this sheet, for example an alternative texture
        public ISprite Sprite(Sheet sheet) =>
            drawable.Sprite(
                sheet,
                source => source switch
                {
                    SheetSource.Cursors_1_6 => Game1.mouseCursors_1_6,
                    _ => Game1.mouseCursors,
                }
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
