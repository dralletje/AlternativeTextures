using System;
using System.Linq;
using Newtonsoft.Json;
using StardewValley;

namespace AlternativeTextures.Framework.Models;

public record UniqueTextureIdentifier(string Owner, ModelIdentifier ForModel, int Variation, Season Season);

/// What's remembered for a thing that has a skin: it looks different in each season
public record TextureIdentifierWithoutSeason(
    [property: JsonProperty(Required = Required.Always)] string Owner,
    [property: JsonProperty(Required = Required.Always)] ModelIdentifier ForModel,
    [property: JsonProperty(Required = Required.Always)] int Variation
);

static class TextureIdentifierWithoutSeasonExtensions
{
    extension(TextureIdentifierWithoutSeason identifier)
    {
        public bool IsDefault => identifier.Owner is AlternativeTextures.DEFAULT_OWNER || identifier.Variation is -1;

        /// What's in saves, next to the number of the variation
        public string LegacyId => $"{identifier.Owner}.{identifier.ForModel.Type}_{identifier.ForModel.String}";
        public string LegacyIdWithVariant => $"{identifier.LegacyId}_{identifier.Variation}";

        public UniqueTextureIdentifier WithSeason(Season season) => new(identifier.Owner, identifier.ForModel, identifier.Variation, season);

        /// From a LegacyId, also an old one with a season at the end. Null when it can't be parsed.
        public static TextureIdentifierWithoutSeason? TryFromString(string name, string variation) =>
            int.TryParse(variation, out var number) && ParseName(name) is var (owner, type, objectName)
                ? new(owner, ModelFor(owner, type, objectName), number)
                : null;

        public static TextureIdentifierWithoutSeason DefaultFor(ModelIdentifier modelIdentifier) =>
            new(AlternativeTextures.DEFAULT_OWNER, modelIdentifier, -1);
    }

    /// The name doesn't say whether it has an item's name or id, so this is what a pack has under it, and otherwise a name
    static ModelIdentifier ModelFor(string owner, TextureType type, string objectName)
    {
        var name = OldNames.Update(type, objectName);
        return AlternativeTextures.textureManager?.ModelForLegacyId($"{owner}.{type}_{name}") ?? type.WithName(name);
    }

    static (string Owner, TextureType Type, string ObjectName)? ParseName(string name)
    {
        if (Enum.GetNames<Season>().FirstOrDefault(season => name.EndsWith($"_{season}")) is { } season)
            name = name[..^(season.Length + 1)];

        /// Mod ids and object names can both have dots (`Author.Pack.Craftable_Author.DgaPack/Item`), so look for `.{Type}_`
        for (var dot = name.IndexOf('.'); dot > 0; dot = name.IndexOf('.', dot + 1))
        {
            /// Enum.TryParse would also take numbers
            if (name[(dot + 1)..].Split('_', 2) is [var type, var objectName] && Enum.GetNames<TextureType>().Contains(type))
                return (name[..dot], Enum.Parse<TextureType>(type), objectName);
        }
        return null;
    }
}
