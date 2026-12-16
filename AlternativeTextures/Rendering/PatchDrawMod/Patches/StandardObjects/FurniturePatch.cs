using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FurniturePatch : PatchTemplate
{
    internal void Apply(Harmony harmony)
    {
        SpriteSwap.In<Furniture>(harmony, nameof(Furniture.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);
        /// On a table
        SpriteSwap.In<Furniture>(harmony, nameof(Furniture.drawAtNonTileSpot), [typeof(SpriteBatch), typeof(Vector2), typeof(float), typeof(float)], SpriteOf);
    }

    private static SwappedSprite? SpriteOf(Furniture furniture, Texture2D sheet, Rectangle area)
    {
        if (furniture.heldObject.Value is { } held and not Furniture && IsWhole(held, sheet, area))
            return ObjectPatch.SpriteOf(held, sheet, area);

        if (SkinOf(furniture) is not { } skin)
            return null;

        /// The frames of an animation are instead of the game's own, like that of a lamp that's on
        var sprite = skin.Animation is null ? area : furniture.sourceRect.Value;
        var x = sprite.X - furniture.defaultSourceRect.X;

        var data = ItemRegistry.GetDataOrErrorItem(furniture.QualifiedItemId);
        if (sheet == data.GetTexture())
            return new(skin.TextureFor(furniture), area with { X = x, Y = 0 });

        /// The part that goes over someone who sits on it. The game has that in another sheet, and skins below the rest.
        if (sheet.Name?.EndsWith("Front") is true)
            return new(skin.TextureFor(furniture), area with { X = x, Y = skin.TextureHeight / 2 });

        return null;
    }

    private static bool IsWhole(StardewValley.Object item, Texture2D sheet, Rectangle area) =>
        ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId) is var data && sheet == data.GetTexture() && area == data.GetSourceRect();
}
