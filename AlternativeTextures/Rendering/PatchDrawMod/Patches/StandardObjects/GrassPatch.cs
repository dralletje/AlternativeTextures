using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class GrassPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<Grass>(
            harmony,
            nameof(Grass.draw),
            [typeof(SpriteBatch)],
            /// The game has three kinds of every tuft, and skins have one
            (grass, _, area) => SkinOf(grass) is { } skin ? new(skin.TextureFor(grass), area with { X = 0, Y = 0 }) : null
        );
}
