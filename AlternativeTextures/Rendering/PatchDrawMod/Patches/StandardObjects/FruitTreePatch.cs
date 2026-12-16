using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FruitTreePatch : PatchTemplate
{
    /// In the game's sheet, every tree has a row this high. A skin has just the one.
    private const int RowHeight = 80;

    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<FruitTree>(
            harmony,
            nameof(FruitTree.draw),
            [typeof(SpriteBatch)],
            /// The fruit on it is from another sheet
            (tree, sheet, area) =>
                sheet == tree.texture && SkinOf(tree) is { } skin
                    ? new(skin.TextureFor(tree), area with { Y = area.Y % RowHeight })
                    : null
        );
}
