using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class GiantCropPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<GiantCrop>(
            harmony,
            nameof(GiantCrop.draw),
            [typeof(SpriteBatch)],
            (crop, _, area) => SkinOf(crop) is { } skin ? new(skin.TextureFor(crop), area with { X = 0, Y = 0 }) : null
        );
}
