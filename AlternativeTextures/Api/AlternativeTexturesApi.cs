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

    public record Skin(string Id, string PackId, string? Name, IReadOnlyList<string> Keywords) : IAlternativeTexturesApi.ISkin;

    public IReadOnlyList<IAlternativeTexturesApi.ISkin> GetSkins(object thing) =>
        PaintableFor(thing) is { } paintable
            ?
            [
                .. TexturesFor(paintable, thing)
                    .Select(texture => new Skin(
                        texture.UniqueIdentifierWithoutSeason.LegacyIdWithVariant,
                        texture.Owner,
                        texture.DisplayName,
                        [.. texture.Keywords]
                    )),
            ]
            : [];

    public string? GetSkin(object thing) =>
        PaintableFor(thing) is { TextureIdentifier: { } texture } paintable
            ? texture switch
            {
                { IsDefault: true } => thing is Building ? null : Default,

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

        var texture = TexturesFor(paintable, thing).FirstOrDefault(x => x.UniqueIdentifierWithoutSeason.LegacyIdWithVariant == skinId);
        if (texture is null)
            return false;
        paintable.ApplyTexture(texture.UniqueIdentifierWithoutSeason);
        return true;
    }

    static List<AlternativeTextureModel> TexturesFor(IPaintable paintable, object thing) =>
        AlternativeTextures.textureManager.GetTexturesForModel(paintable.ModelIdentifier, LocationOf(thing)?.GetSeason() ?? Game1.season);

    static GameLocation? LocationOf(object thing) =>
        thing switch
        {
            StardewValley.Object placed => placed.Location,
            TerrainFeature feature => feature.Location,
            Building building => building.GetParentLocation(),
            Character character => character.currentLocation,
            _ => null,
        };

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
