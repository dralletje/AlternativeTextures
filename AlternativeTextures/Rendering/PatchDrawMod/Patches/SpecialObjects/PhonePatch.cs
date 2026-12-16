using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class PhonePatch : PatchTemplate
{
    /// Only the handset: the game draws the phone itself like any other object, see ObjectPatch
    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<Phone>(
            harmony,
            nameof(Phone.draw),
            [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)],
            (phone, sheet, area) =>
                sheet == ItemRegistry.GetDataOrErrorItem(phone.QualifiedItemId).GetTexture() && SkinOf(phone) is { } skin
                    ? new(skin.TextureFor(phone), area with { X = ((ObjectPatch.IndexOf(phone, sheet, area) - phone.ParentSheetIndex) * 16) + (area.X % 16), Y = area.Y % 32 })
                    : null
        );
}
