using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class BushPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) => SpriteSwap.In<Bush>(harmony, nameof(Bush.draw), [typeof(SpriteBatch)], SpriteOf);

    private static SwappedSprite? SpriteOf(Bush bush, Texture2D sheet, Rectangle area)
    {
        /// Its shadow is from another sheet
        if (sheet != Bush.texture.Value || SkinOf(bush) is not { } skin)
            return null;

        var x =
            /// How old it is, and then with leaves to pick. The game has that for every season.
            bush.size.Value == Bush.greenTeaBush ? area.X % 64
            /// The second sprite has the berries
            : bush.tileSheetOffset.Value == 1 && bush.inBloom() ? 32
            : 0;
        return new(skin.TextureFor(bush), area with { X = x, Y = 0 });
    }
}
