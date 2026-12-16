using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class CrabPotPatch : PatchTemplate
{
    /// Empty, with bait, and with a catch
    private const int Sprites = 5;

    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<CrabPot>(harmony, nameof(CrabPot.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);

    private static SwappedSprite? SpriteOf(CrabPot pot, Texture2D sheet, Rectangle area)
    {
        if (sheet != ItemRegistry.GetDataOrErrorItem(pot.QualifiedItemId).GetTexture() || SkinOf(pot) is not { } skin)
            return null;

        /// What it caught comes right after it on the sheet
        var index = ObjectPatch.IndexOf(pot, sheet, area) - pot.ParentSheetIndex;
        return index is >= 0 and < Sprites ? new(skin.TextureFor(pot), area with { X = index * skin.TextureWidth, Y = 0 }) : null;
    }
}
