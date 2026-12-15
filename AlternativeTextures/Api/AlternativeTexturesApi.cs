using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;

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

        public Texture2D? GetPortrait(Season season) => textures.GetValueOrNull(season)?.Portrait;
    }

    public IReadOnlyList<IAlternativeTexturesApi.ISkin> GetSkins(object thing) =>
        PaintableFor(thing) is { } paintable
            ?
            [.. TexturesFor(paintable).GroupBy(texture => texture.UniqueIdentifierWithoutSeason).Select(textures => new Skin(textures))]
            : [];

    public IAlternativeTexturesApi.ISkin? GetSkinById(string skinId) =>
        AlternativeTextures.textureManager.GetAllTextures().Where(texture => !texture.UniqueIdentifier.IsDefault && texture.LegacyIdWithVariant == skinId).ToList() is { Count: > 0 } textures
            ? new Skin(textures)
            : null;

    public string? GetKind(object thing) =>
        PaintableFor(thing)?.ModelIdentifier is { } model ? $"{model.Type}_{model.String}" : null;

    public string? GetSkin(object thing) => IdOf(PaintableFor(thing)?.TextureIdentifier);

    public string? GetOwnSkin(object thing) => PaintableFor(thing) is IHasChoices paintable ? IdOf(Choices.OfMod(paintable, modId)) : null;

    public string? GetPlayerSkin(object thing) => PaintableFor(thing) is IHasChoices paintable ? IdOf(Choices.OfPlayer(paintable)) : null;

    public bool SetSkin(object thing, string? skinId) => Choose(thing, skinId, byPlayer: false);

    public bool SetPlayerSkin(object thing, string? skinId) => Choose(thing, skinId, byPlayer: true);

    bool Choose(object thing, string? skinId, bool byPlayer)
    {
        if (PaintableFor(thing) is not { } paintable)
            return false;

        var texture = skinId switch
        {
            null => null,
            Default => TextureIdentifierWithoutSeason.DefaultFor(paintable.ModelIdentifier),
            _ => TexturesFor(paintable).FirstOrDefault(x => x.UniqueIdentifierWithoutSeason.LegacyIdWithVariant == skinId)?.UniqueIdentifierWithoutSeason,
        };
        if (texture is null && skinId is not null)
            return false;

        if (paintable is IHasChoices hasChoices)
            Choices.Choose(hasChoices, modId, byPlayer, texture);
        else
            paintable.ApplyTexture(texture);
        return true;
    }

    static string? IdOf(TextureIdentifierWithoutSeason? texture) =>
        texture is null ? null
        : texture.IsDefault ? Default
        : texture.LegacyIdWithVariant;

    /// Packs can also say something about the game's own look (variation -1): that's no skin
    static IEnumerable<AlternativeTextureModel> TexturesFor(IPaintable paintable) =>
        AlternativeTextures.textureManager.GetTexturesForModel(paintable.ModelIdentifier).Where(texture => !texture.UniqueIdentifier.IsDefault);

    static IPaintable? PaintableFor(object thing) =>
        thing switch
        {
            WorldObject worldObject => IPaintable.From(worldObject),
            StardewValley.Object placed => IPaintable.From(placed),
            TerrainFeature feature => IPaintable.From(feature),
            Building building => IPaintable.From(building),
            Character character => IPaintable.From(character),
            null => throw new ArgumentNullException(nameof(thing)),
            _ => throw new ArgumentException($"Alternative Textures has no skins for a {thing.GetType()}", nameof(thing)),
        };
}
