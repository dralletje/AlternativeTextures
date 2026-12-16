using System.Runtime.CompilerServices;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.Entities;

/// Puts the texture of a skin in a creature's sprite. The game loads its own into that now and then, like when a chick grows up,
/// so it has to be put in again, and back to normal when the skin is gone.
static class CreatureSprite
{
    /// The sprites that have our texture in them
    private static readonly ConditionalWeakTable<AnimatedSprite, object?> Swapped = [];

    /// Cheap when nothing changed, so it can be called every update and draw. `null` is the game's own texture.
    public static void Show(AnimatedSprite? sprite, Texture2D? texture)
    {
        /// Reading `Texture` makes the game load its own texture first if it still has to: doing that later would
        /// overwrite ours.
        if (sprite?.Texture is not { } current)
            return;

        if (texture is not null)
        {
            if (ReferenceEquals(current, texture))
                return;
            sprite.spriteTexture = texture;
            sprite.UpdateSourceRect();
            Swapped.AddOrUpdate(sprite, null);
        }
        else if (Swapped.Remove(sprite))
        {
            /// Makes the game load its own texture again, which also updates the source rectangle
            sprite.loadedTexture = null;
            _ = sprite.Texture;
        }
    }
}
