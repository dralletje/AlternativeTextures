using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class IndoorPotPatch : PatchTemplate
{
    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<IndoorPot>(
            harmony,
            nameof(IndoorPot.draw),
            [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)],
            (pot, sheet, area) =>
                sheet == ItemRegistry.GetDataOrErrorItem(pot.QualifiedItemId).GetTexture() && SkinOf(pot) is { } skin
                    ? new(skin.TextureFor(pot), area with { X = ((ObjectPatch.IndexOf(pot, sheet, area) - pot.ParentSheetIndex) * 16) + (area.X % 16), Y = area.Y % 32 })
                    : null
        );
}
