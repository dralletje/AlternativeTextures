using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class BedFurniturePatch : PatchTemplate
{
    /// For one that's placed. In the player's hand it's drawn like any other furniture, see FurniturePatch.
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<BedFurniture>(
            harmony,
            nameof(BedFurniture.draw),
            [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)],
            (bed, _, area) => SkinOf(bed) is { } skin ? new(skin.TextureFor(bed), area with { X = area.X - bed.defaultSourceRect.X, Y = 0 }) : null
        );
}
