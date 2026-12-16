using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures;

/// Every mod gets its own, so we know whose choices are whose. SMAPI needs this to be public.
public class AlternativeTexturesApi(string modId) : IAlternativeTexturesApi
{
    const string Default = "Default";

    /// One skin: its texture for every season it has one for
    public class Skin : IAlternativeTexturesApi.ISkin
    {
        readonly Dictionary<Season, AlternativeTextureModel> textures;
        readonly AlternativeTextureModel first;

        internal Skin(IEnumerable<AlternativeTextureModel> textures)
        {
            this.textures = textures.ToDictionary(texture => texture.Season);
            first = this.textures.Values.First();
            Keywords = [.. this.textures.Values.SelectMany(texture => texture.Keywords).Distinct()];
            Seasons = [.. this.textures.Keys.OrderBy(season => season)];
        }

        public string Id => first.LegacyIdWithVariant;
        public string PackId => first.Owner;
        public string? Name => first.DisplayName;
        public IReadOnlyList<string> Keywords { get; }
        public IReadOnlyList<Season> Seasons { get; }
        public Point SpriteSize => new(first.TextureWidth, first.TextureHeight);

        public Texture2D? GetTexture(Season season) => textures.GetValueOrNull(season)?.Texture;

        public Texture2D? GetCurrentTexture(WorldObject thing, Season season) =>
            textures
                .GetValueOrNull(season)
                ?.TextureFor(
                    thing switch
                    {
                        WorldObject.Object(var placed) => placed,
                        WorldObject.TerrainFeature(var feature) => feature,
                        WorldObject.Building(var building) => building,
                        WorldObject.Creature(var creature) => creature,
                        _ => null,
                    }
                );

        public bool IsAnimated => textures.Values.Any(texture => texture.Animation is not null);

        public Texture2D? GetPortrait(Season season) => textures.GetValueOrNull(season)?.Portrait;
    }

    public IReadOnlyList<IAlternativeTexturesApi.ISkin> GetSkins(WorldObject thing) =>
        IPaintable.From(thing) is { } paintable
            ?
            [.. TexturesFor(paintable).GroupBy(texture => texture.UniqueIdentifierWithoutSeason).Select(textures => new Skin(textures))]
            : [];

    public IAlternativeTexturesApi.ISkin? GetSkinById(string skinId) =>
        AlternativeTextures.textureManager.GetAllTextures().Where(texture => !texture.UniqueIdentifier.IsDefault && texture.LegacyIdWithVariant == skinId).ToList() is { Count: > 0 } textures
            ? new Skin(textures)
            : null;

    public string? GetKind(WorldObject thing) =>
        IPaintable.From(thing)?.ModelIdentifier is { } model ? $"{model.Type}_{model.String}" : null;

    public string? GetSkin(WorldObject thing) => IdOf(IPaintable.From(thing)?.TextureIdentifier);

    public bool SetSkin(WorldObject thing, string? skinId, SkinPriority priority = SkinPriority.Automatic)
    {
        if (IPaintable.From(thing) is not { } paintable || !TryFind(paintable, skinId, out var texture))
            return false;

        if (paintable is IHasChoices hasChoices)
            Choices.Choose(hasChoices, modId, (int)priority, texture);
        else
            paintable.ApplyTexture(texture);
        return true;
    }

    public bool SetLocalSkin(WorldObject thing, string? skinId)
    {
        if (IPaintable.From(thing) is not IHasChoices paintable || !TryFind(paintable, skinId, out var texture))
            return false;
        LocalSkins.Set(paintable, modId, texture);
        return true;
    }

    /// null is for no skin, so that's found
    static bool TryFind(IPaintable paintable, string? skinId, out TextureIdentifierWithoutSeason? texture)
    {
        texture = skinId switch
        {
            null => null,
            Default => TextureIdentifierWithoutSeason.DefaultFor(paintable.ModelIdentifier),
            _ => TexturesFor(paintable).FirstOrDefault(x => x.UniqueIdentifierWithoutSeason.LegacyIdWithVariant == skinId)?.UniqueIdentifierWithoutSeason,
        };
        return texture is not null || skinId is null;
    }

    static string? IdOf(TextureIdentifierWithoutSeason? texture) =>
        texture is null ? null
        : texture.IsDefault ? Default
        : texture.LegacyIdWithVariant;

    /// Packs can also say something about the game's own look (variation -1): that's no skin
    static IEnumerable<AlternativeTextureModel> TexturesFor(IPaintable paintable) =>
        AlternativeTextures.textureManager.GetTexturesForModel(paintable.ModelIdentifier).Where(texture => !texture.UniqueIdentifier.IsDefault);
}
