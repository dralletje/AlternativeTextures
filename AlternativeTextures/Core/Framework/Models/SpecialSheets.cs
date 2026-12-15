using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.Framework.Models;

/// A skin's own versions of the extra sheets that villagers have, by what the game puts after their name: "Beach" for
/// Characters/Abigail_Beach. Works for any that the game, or another mod, has.
public sealed class SpecialSheets(string debugName, IReadOnlyDictionary<string, ImageBytes> images)
{
    readonly Dictionary<string, Texture2D> textures = new(StringComparer.OrdinalIgnoreCase);

    public Texture2D? Get(string suffix)
    {
        if (textures.TryGetValue(suffix, out var texture))
            return texture;
        if (!images.TryGetValue(suffix, out var image))
            return null;
        texture = new Texture2D(Game1.graphics.GraphicsDevice, image.Width, image.Height) { Name = $"{debugName}_{suffix}" };
        texture.SetData(image.Bytes);
        return textures[suffix] = texture;
    }
}
