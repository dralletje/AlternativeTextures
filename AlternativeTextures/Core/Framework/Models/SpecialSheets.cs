using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace AlternativeTextures.Framework.Models;

/// A skin's own versions of a villager's extra sheets, by what's after the name: "Beach" for Characters/Abigail_Beach
public sealed class SpecialSheets(string debugName, IReadOnlyDictionary<string, ImageBytes> images)
{
    readonly Dictionary<string, Texture2D> textures = [with(StringComparer.OrdinalIgnoreCase)];

    public Texture2D? Get(string suffix)
    {
        if (textures.TryGetValue(suffix, out var texture))
            return texture;
        return images.TryGetValue(suffix, out var image) ? textures[suffix] = image.ToTexture($"{debugName}_{suffix}") : null;
    }
}
