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

/// SMAPI needs this to be public
public class AlternativeTexturesApi : IAlternativeTexturesApi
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
