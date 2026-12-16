using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class CropPatch : PatchTemplate
{
    public override void Apply(Harmony harmony)
    {
        SpriteSwap.In<Crop>(harmony, nameof(Crop.draw), [typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float)], SpriteOf);
        /// In a garden pot
        SpriteSwap.In<Crop>(harmony, nameof(Crop.drawWithOffset), [typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float), typeof(Vector2)], SpriteOf);
    }

    private static SwappedSprite? SpriteOf(Crop crop, Texture2D sheet, Rectangle area)
    {
        if (crop.dead.Value || crop.Dirt is not { } dirt || SkinOfCrop(dirt) is not { } skin)
            return null;

        /// Ginger and such have just one sprite
        if (crop.forageCrop.Value)
            return new(skin.TextureFor(dirt), area with { X = 0, Y = 0 });

        /// The game's sheet has two crops next to each other
        return sheet == crop.DrawnCropTexture ? new(skin.TextureFor(dirt), area with { X = area.X % 128, Y = area.Y % 32 }) : null;
    }
}
