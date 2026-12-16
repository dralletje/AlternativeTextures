using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.Framework.Models;

public record UniqueTextureIdentifier()
{
    public required string Owner { get; init; }
    public required ModelIdentifier ForModel { get; init; }
    public required int Variation { get; init; }
    public required Season Season { get; init; }

    [SetsRequiredMembers]
    public UniqueTextureIdentifier(string owner, ModelIdentifier forModel, int variation, Season season)
        : this()
    {
        Owner = owner;
        ForModel = forModel;
        Variation = variation;
        Season = season;
    }
}

static class UniqueTextureIdentifierExtensions
{
    /// An old id doesn't say whether `objectName` is an item name or an item id (`ItemId` in texture.json),
    /// so use whatever model a pack registered under that id, and assume a name otherwise.
    internal static ModelIdentifier ModelForOldId(string owner, TextureType type, string objectName)
    {
        var name = OldNames.Update(type, objectName);
        return (AlternativeTextures.textureManager is { } manager ? manager.ModelForLegacyId($"{owner}.{type}_{name}") : null)
            ?? type.WithName(name);
    }

    extension(UniqueTextureIdentifier identifier)
    {
        /// Returns null when `name` isn't a valid `{owner}.{Type}_{objectName}[_{Season}]` id.
        public static (string owner, TextureType type, string objectName, Season? season)? TryParseOldId(string name)
        {
            var nameWithoutSeason = name;
            var season = (Season?)null;
            foreach (var s in Enum.GetValues<Season>())
            {
                var seasonSuffix = $"_{s}";
                if (name.EndsWith(seasonSuffix))
                {
                    season = s;
                    nameWithoutSeason = name[..^seasonSuffix.Length];
                }
            }

            /// Both the owner (a mod id) and the object name can contain dots, e.g.
            /// `Author.Pack.Craftable_Author.DgaPack/Item`, so split at the first `.{Type}_`.
            for (var dot = nameWithoutSeason.IndexOf('.'); dot > 0; dot = nameWithoutSeason.IndexOf('.', dot + 1))
            {
                var typeAndName = nameWithoutSeason[(dot + 1)..];
                var underscore = typeAndName.IndexOf('_');
                if (underscore <= 0)
                    continue;

                /// Only real names: Enum.TryParse would also accept numbers like "3"
                var typeString = typeAndName[..underscore];
                if (!Enum.GetNames<TextureType>().Contains(typeString) || !Enum.TryParse<TextureType>(typeString, out var type))
                    continue;

                return (nameWithoutSeason[..dot], type, typeAndName[(underscore + 1)..], season);
            }
            return null;
        }

        public static (string owner, TextureType type, string objectName, Season? season) ParseOldId(string name) =>
            TryParseOldId(name) ?? throw new ArgumentException($"Not a valid name '{name}'");

        /// Falls back to the current season when the id has no season suffix.
        /// `Game1.season` is used because `Game1.currentLocation` is null on the title screen/while loading.
        public static UniqueTextureIdentifier? TryFromString(string name, int variation) =>
            TryParseOldId(name) is { } parsed
                ? new()
                {
                    ForModel = ModelForOldId(parsed.owner, parsed.type, parsed.objectName),
                    Owner = parsed.owner,
                    Variation = variation,
                    Season = parsed.season ?? Game1.season,
                }
                : null;

        public static UniqueTextureIdentifier? TryFromString(string name, string variationString) =>
            int.TryParse(variationString, out var variation) ? TryFromString(name, variation) : null;

        public static UniqueTextureIdentifier FromString(string name, int variation) =>
            TryFromString(name, variation) ?? throw new ArgumentException($"Not a valid name '{name}'");

        public static UniqueTextureIdentifier FromString(string name, string variationString) =>
            FromString(name, int.Parse(variationString));

        public bool IsDefault => identifier.Owner is AlternativeTextures.DEFAULT_OWNER || identifier.Variation is -1;

        public string LegacyId => $"{identifier.Owner}.{identifier.ForModel.Type}_{identifier.ForModel.String}";

        public TextureIdentifierWithoutSeason WithoutSeason =>
            new(identifier.Owner, identifier.ForModel, identifier.Variation);
    }
}

public record TextureIdentifierWithoutSeason(
    [property: JsonProperty(Required = Required.Always)] string Owner,
    [property: JsonProperty(Required = Required.Always)] ModelIdentifier ForModel,
    [property: JsonProperty(Required = Required.Always)] int Variation
)
{ }

static class TextureIdentifierWithoutSeasonExtensions
{
    extension(TextureIdentifierWithoutSeason identifier)
    {
        public bool IsDefault => identifier.Owner is AlternativeTextures.DEFAULT_OWNER || identifier.Variation is -1;

        public string LegacyId => $"{identifier.Owner}.{identifier.ForModel.Type}_{identifier.ForModel.String}";
        public string LegacyIdWithVariant =>
            $"{identifier.Owner}.{identifier.ForModel.Type}_{identifier.ForModel.String}_{identifier.Variation}";

        public UniqueTextureIdentifier WithSeason(Season season) =>
            new(identifier.Owner, identifier.ForModel, identifier.Variation, season);

        /// Returns null when `name` can't be parsed.
        public static TextureIdentifierWithoutSeason? TryFromString(string name, int variation) =>
            UniqueTextureIdentifier.TryParseOldId(name) is { } parsed
                ? new(parsed.owner, UniqueTextureIdentifierExtensions.ModelForOldId(parsed.owner, parsed.type, parsed.objectName), variation)
                : null;

        public static TextureIdentifierWithoutSeason? TryFromString(string name, string variationString) =>
            int.TryParse(variationString, out var variation) ? TryFromString(name, variation) : null;

        public static TextureIdentifierWithoutSeason FromString(string name, int variation) =>
            TryFromString(name, variation) ?? throw new ArgumentException($"Not a valid name '{name}'");

        public static TextureIdentifierWithoutSeason FromString(string name, string variationString) =>
            FromString(name, int.Parse(variationString));

        public static TextureIdentifierWithoutSeason DefaultFor(ModelIdentifier modelIdentifier) =>
            new(AlternativeTextures.DEFAULT_OWNER, modelIdentifier, -1);
    }
}

public record TextureQuery
{
    public required ModelIdentifier ModelIdentifier;
    public required Season Season;
}

public record ImageBytes
{
    public required int Width;
    public required int Height;
    public required byte[] Bytes;
}

public partial record AlternativeTextureModel
{
    public required ModelIdentifier ForModel;
    public required Season Season;
    public required IManifest PackManifest;
    public required int Variation;

    public required string? DisplayName;
    public required int TextureWidth;
    public required int TextureHeight;

    public required ImageBytes TextureRaw;

    /// What they look like in conversations. Only for villagers, and optional.
    public ImageBytes? PortraitRaw;

    /// Only for villagers: what they look like when the game gives them other clothes
    public SpecialSheets? SpecialTextures;
    public SpecialSheets? SpecialPortraits;

    public bool IgnoreBuildingColorMask; // Only usable by Type == "Building"
    public List<string> Keywords = [];
    public List<AnimationModel> Animation = [];
}

partial record AlternativeTextureModel
{
    public string Owner => PackManifest.UniqueID;
    public UniqueTextureIdentifier UniqueIdentifier => field ??= new(Owner, ForModel, Variation, Season);
    public TextureIdentifierWithoutSeason UniqueIdentifierWithoutSeason => field ??= new(Owner, ForModel, Variation);
    public Texture2D Texture => field ??= this.CreateTexture(TextureRaw);
    public Texture2D? Portrait => field ??= PortraitRaw is { } portrait ? this.CreateTexture(portrait, "/Portrait") : null;
}

static class AlternativeTextureModelExtensions
{
    extension(AlternativeTextureModel textureModel)
    {
        public Texture2D CreateTexture(ImageBytes image, string nameSuffix = "")
        {
            var texture = new Texture2D(
                Game1.graphics.GraphicsDevice,
                image.Width,
                image.Height
            )
            {
                /// Name is just for debugging purposes
                Name =
                    $"{textureModel.Owner}/{textureModel.ForModel.Type}/{textureModel.ForModel.String}/{textureModel.Variation}{nameSuffix}",
            };
            texture.SetData(image.Bytes);
            return texture;
        }

        /////////////////////////////

        /// <summary>
        /// This is what is currently saved to items, so we need it for compatibitily.
        /// Biggest problem is that it does not contain the variant, that is currently stored separately.
        /// This is still used for a bunch of lookups, so as a workaround `.getTexture(int variation)` will
        /// actually look up the actual texture model in the list of all textures.
        /// </summary>
        internal string LegacyId => $"{textureModel.Owner}.{textureModel.ForModel.Type}_{textureModel.ForModel.String}";
        internal string LegacyIdWithVariant =>
            $"{textureModel.Owner}.{textureModel.ForModel.Type}_{textureModel.ForModel.String}_{textureModel.Variation}";

        [Obsolete("Use `.LegacyId`")]
        internal string TextureId => textureModel.LegacyId;

        public static int MAX_TEXTURE_HEIGHT => 16384;

        [Obsolete("Variations are separate entities now")]
        public int GetVariations()
        {
            return 1;
        }

        [Obsolete("Use version without variation")]
        public List<AnimationModel> GetAnimationData(int variation) => [];

        public List<AnimationModel> GetAnimationData() => [];

        [Obsolete("Use version without variation")]
        public AnimationModel? GetAnimationDataAtIndex(int variation, int index) => null;

        public AnimationModel? GetAnimationDataAtIndex(int index) => null;

        [Obsolete("Should get `.Texture` directly")]
        public Texture2D GetTexture(int variation)
        {
            var identifier = textureModel.UniqueIdentifier with { Variation = variation };
            var texture =
                AlternativeTextures.textureManager.GetTexture(identifier)
                ?? throw new ArgumentException($"Can't found texture for {identifier}");

            if (texture.Texture.IsDisposed)
            {
                Monitor.LogOnce(
                    $"Error drawing the texture {textureModel.TextureId}: It was incorrectly disposed!",
                    StardewModdingAPI.LogLevel.Warn
                );
                Monitor.LogOnce(textureModel.ToString(), LogLevel.Trace);
                return AlternativeTextures.textureManager.ErrorTexture;
            }

            return texture.Texture;
        }

        [Obsolete("Smakes Smo Smense!!!!")]
        public int GetTextureOffset(int _) => 0;

        [Obsolete("Just compare the `.ForModel.Type`")]
        public string? ItemName => textureModel.ForModel.IsName ? textureModel.ForModel.String : null;

        [Obsolete("Use version without variation")]
        public int GetNextValidFrameFromIndex(int variation, int index, bool isMachineActive) => 0;

        [Obsolete("Use version without variation")]
        public Color GetRandomTint(int? variation) => Color.White;

        [Obsolete("Use version without variation")]
        public bool HasAnimation(int variation) => false;

        [Obsolete("Use version without variation")]
        public bool HasTint(int variation) => false;

        [Obsolete("Use version without variation")]
        internal bool IsFrameValid(int variation, int currentFrame, bool isMachineActive) => false;

        [Obsolete("Use `.ForModel.Type")]
        internal string GetTextureType() => textureModel.ForModel.Type.ToString();

        ///////////////////////////////////////////////////

        public int GetNextValidFrameFromIndex(int index, bool isMachineActive) => 0;

        public Color GetRandomTint() => Color.White;

        public bool HasAnimation() => false;

        public bool HasTint() => false;

        public string TexturePath =>
            $"{AlternativeTextures.TEXTURE_TOKEN_HEADER}{textureModel.Owner}/{textureModel.ForModel.Type}/{textureModel.ForModel.String}/{textureModel.Variation}/{textureModel.Season}";

        internal bool IsFrameValid(int currentFrame, bool isMachineActive) => false;
    }
}
