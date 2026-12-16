using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.Framework.Models;

/// RGBA, premultiplied
public record ImageBytes
{
    public required int Width;
    public required int Height;
    public required byte[] Bytes;
}

/// One variation of a skin from a pack, for one thing in one season
public record AlternativeTextureModel
{
    public required ModelIdentifier ForModel;
    public required Season Season;
    public required IManifest PackManifest;
    public required int Variation;

    public required string? DisplayName;
    public required int TextureWidth;
    public required int TextureHeight;

    public required ImageBytes TextureRaw;

    /// What a villager looks like in conversations
    public ImageBytes? PortraitRaw;

    /// For a villager in other clothes, and for a chest with a color (ColoredTexture)
    public SpecialSheets? SpecialTextures;
    public SpecialSheets? SpecialPortraits;

    /// Only for buildings
    public bool IgnoreBuildingColorMask;
    public List<string> Keywords = [];
    public SkinAnimation? Animation;

    ///////////////////////////////////////////////////////////////

    public string Owner => PackManifest.UniqueID;
    public UniqueTextureIdentifier UniqueIdentifier => field ??= new(Owner, ForModel, Variation, Season);
    public TextureIdentifierWithoutSeason UniqueIdentifierWithoutSeason => field ??= new(Owner, ForModel, Variation);

    internal string LegacyId => new TextureIdentifierWithoutSeason(Owner, ForModel, Variation).LegacyId;
    internal string LegacyIdWithVariant => new TextureIdentifierWithoutSeason(Owner, ForModel, Variation).LegacyIdWithVariant;

    public string TexturePath => field ??= $"{AlternativeTextures.TEXTURE_TOKEN_HEADER}{Owner}/{ForModel.Type}/{ForModel.String}/{Variation}/{Season}";

    public Texture2D Texture => field ??= CreateTexture(TextureRaw);
    public Texture2D? Portrait => field ??= PortraitRaw is { } portrait ? CreateTexture(portrait, "/Portrait") : null;

    internal const string ColoredSuffix = "Colored";

    /// For a chest with a color: a row of sprites (the body and the lid) that gets the color, and a row that goes over it
    public Texture2D? ColoredTexture => SpecialTextures?.Get(ColoredSuffix);

    public Texture2D UsableTexture()
    {
        if (!Texture.IsDisposed)
            return Texture;

        Monitor.LogOnce($"Error drawing the texture {LegacyId}: It was incorrectly disposed!", LogLevel.Warn);
        Monitor.LogOnce(ToString(), LogLevel.Trace);
        return AlternativeTextures.textureManager.ErrorTexture;
    }

    ///////////////////////////////////////////////////////////////

    /// Only made for the frames that are drawn
    private Dictionary<Rectangle, Texture2D>? frames;
    private Dictionary<int, string>? framePaths;

    public Texture2D GetFrame(Rectangle area)
    {
        frames ??= [];
        if (!frames.TryGetValue(area, out var frame) || frame.IsDisposed)
            frames[area] = frame = CreateFrame(area);
        return frame;
    }

    public string GetFramePath(int frame)
    {
        framePaths ??= [];
        if (!framePaths.TryGetValue(frame, out var path))
            framePaths[frame] = path = $"{TexturePath}/{frame}";
        return path;
    }

    public Texture2D CreateFrame(Rectangle area)
    {
        var bytes = new byte[area.Width * area.Height * 4];
        for (var y = 0; y < area.Height; y++)
            Buffer.BlockCopy(TextureRaw.Bytes, (((area.Y + y) * TextureRaw.Width) + area.X) * 4, bytes, y * area.Width * 4, area.Width * 4);
        return CreateTexture(new() { Width = area.Width, Height = area.Height, Bytes = bytes }, $"/Frame at {area.X}");
    }

    public Texture2D CreateTexture(ImageBytes image, string nameSuffix = "") =>
        image.ToTexture($"{Owner}/{ForModel.Type}/{ForModel.String}/{Variation}{nameSuffix}");
}

static class ImageBytesExtensions
{
    /// The name is only for debugging
    public static Texture2D ToTexture(this ImageBytes image, string name)
    {
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, image.Width, image.Height) { Name = name };
        texture.SetData(image.Bytes);
        return texture;
    }
}
