using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures;

/// SMAPI needs this to be public
public class AlternativeTexturesApi : IAlternativeTexturesApi
{
    const string Default = "Default";

    public record Skin(string Id, string PackId, string? Name, IReadOnlyList<string> Keywords, IReadOnlyList<Season> Seasons)
        : IAlternativeTexturesApi.ISkin;

    public IReadOnlyList<IAlternativeTexturesApi.ISkin> GetSkins(object thing) =>
        PaintableFor(thing) is { } paintable
            ?
            [
                .. TexturesFor(paintable)
                    .GroupBy(texture => texture.UniqueIdentifierWithoutSeason)
                    .Select(textures => new Skin(
                        textures.Key.LegacyIdWithVariant,
                        textures.Key.Owner,
                        textures.First().DisplayName,
                        [.. textures.SelectMany(texture => texture.Keywords).Distinct()],
                        [.. textures.Select(texture => texture.Season).OrderBy(season => season)]
                    )),
            ]
            : [];

    public string? GetSkin(object thing) =>
        PaintableFor(thing) is { TextureIdentifier: { } texture } paintable
            ? texture switch
            {
                { IsDefault: true } => Default,

                /// Animals keep the name of what they were when they got it, but show the texture for what they are now
                _ when thing is FarmAnimal => (texture with { ForModel = paintable.ModelIdentifier }).LegacyIdWithVariant,

                _ => texture.LegacyIdWithVariant,
            }
            : null;

    public bool SetSkin(object thing, string? skinId)
    {
        if (PaintableFor(thing) is not { } paintable)
            return false;

        if (skinId is null or Default)
        {
            paintable.ApplyTexture(skinId is null ? null : TextureIdentifierWithoutSeason.DefaultFor(paintable.ModelIdentifier));
            return true;
        }

        var texture = TexturesFor(paintable).FirstOrDefault(x => x.UniqueIdentifierWithoutSeason.LegacyIdWithVariant == skinId);
        if (texture is null)
            return false;
        paintable.ApplyTexture(texture.UniqueIdentifierWithoutSeason);
        return true;
    }

    static IReadOnlyList<AlternativeTextureModel> TexturesFor(IPaintable paintable) =>
        AlternativeTextures.textureManager.GetTexturesForModel(paintable.ModelIdentifier);

    static IPaintable? PaintableFor(object thing) =>
        thing switch
        {
            StardewValley.Object placed => IPaintable.From(placed),
            TerrainFeature feature => IPaintable.From(feature),
            Building building => IPaintable.From(building),
            Character character => IPaintable.From(character),
            null => throw new ArgumentNullException(nameof(thing)),
            _ => throw new ArgumentException($"Alternative Textures has no skins for a {thing.GetType()}", nameof(thing)),
        };
}
