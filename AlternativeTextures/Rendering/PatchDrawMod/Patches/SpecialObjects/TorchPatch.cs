using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class TorchPatch : PatchTemplate
{
    /// The game draws campfires and braziers themselves like any other object (see ObjectPatch), and their flames here
    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<Torch>(harmony, nameof(Torch.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);

    private static SwappedSprite? SpriteOf(Torch torch, Texture2D sheet, Rectangle area)
    {
        /// The ash of a torch is from its own sheet, one pixel at a time
        if (area.Width == 1 || sheet != ItemRegistry.GetDataOrErrorItem(torch.QualifiedItemId).GetTexture() || SkinOf(torch) is not { } skin)
            return null;

        if (!torch.bigCraftable.Value)
            return new(skin.TextureFor(torch), area with { X = 0, Y = area.Y % 16 });

        /// What's left is the front of a cookout kit, which goes over its flames. Without one, there's just the kit behind them.
        var texture = skin.TextureFor(torch);
        return new(texture, texture.Width >= 32 ? area with { X = 16, Y = 0 } : Rectangle.Empty);
    }
}
