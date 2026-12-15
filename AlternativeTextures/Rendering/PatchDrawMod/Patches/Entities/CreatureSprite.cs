using System.Runtime.CompilerServices;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.Entities;

/// Makes a creature's sprite use an alternative texture.
///
/// A sprite keeps the texture we put in it until the game loads another asset into it (a chick growing up, say), so we
/// have to put it in again when that happens, and put the game's own texture back when the alternative one is cleared.
static class CreatureSprite
{
    /// The sprites that have our texture in them
    private static readonly ConditionalWeakTable<AnimatedSprite, object?> Swapped = [];

    /// Cheap when nothing changed, so it can be called every update and draw. `null` is the game's own texture.
    public static void Show(AnimatedSprite? sprite, AlternativeTextureModel? model)
    {
        /// Reading `Texture` makes the game load its own texture first if it still has to: doing that later would
        /// overwrite ours.
        if (sprite?.Texture is not { } current)
            return;

        if (model is not null)
        {
            if (ReferenceEquals(current, model.Texture))
                return;
            sprite.spriteTexture = model.Texture;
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
