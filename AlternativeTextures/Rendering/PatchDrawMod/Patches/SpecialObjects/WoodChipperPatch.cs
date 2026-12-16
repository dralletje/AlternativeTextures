using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class WoodChipperPatch : PatchTemplate
{
    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<WoodChipper>(
            harmony,
            nameof(WoodChipper.draw),
            [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)],
            /// Some of these are just a part of a sprite
            (chipper, sheet, area) =>
                sheet == ItemRegistry.GetDataOrErrorItem(chipper.QualifiedItemId).GetTexture() && SkinOf(chipper) is { } skin
                    ? new(skin.TextureFor(chipper), area with { X = ((ObjectPatch.IndexOf(chipper, sheet, area) - chipper.ParentSheetIndex) * 16) + (area.X % 16), Y = area.Y % 32 })
                    : null
        );
}
