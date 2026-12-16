using System;
using System.Text.Json.Serialization;

namespace AlternativeTextures.Framework;

public enum TextureType
{
    Unknown,
    Craftable,
    Grass,
    Tree,
    FruitTree,
    Crop,
    GiantCrop,
    ResourceClump,
    Bush,
    Flooring,
    Furniture,
    Character,
    Building,
    Decoration,
    ArtifactSpot,
}

public static class TextureTypeExtensions
{
    public static ModelIdentifier WithName(this TextureType type, string name) =>
        new()
        {
            Type = type,
            IsName = true,
            String = name,
        };
}

/// Things that packs and saves know by the name they had before
public static class OldNames
{
    public static string Update(TextureType type, string name) =>
        (type, name.ToLowerInvariant()) switch
        {
            /// One building with several looks since Stardew Valley 1.6
            (TextureType.Building, "log cabin" or "plank cabin" or "stone cabin") => "Cabin",

            /// Was a normal Stable with a special number, before mods could add their own buildings. Its tractor is still a
            /// horse, see ModelIdentifier.From.
            (TextureType.Building, "tractor garage") => "Pathoschild.TractorMod_Stable",

            _ => name,
        };
}

public record ModelIdentifier
{
    [JsonInclude]
    public required TextureType Type;

    [JsonInclude]
    public required bool IsName;

    [JsonInclude]
    public required string String;

    public override string ToString()
    {
        return $"{String} ({Type})";
    }
}

public static class ModelIdentifierExtensions
{
    extension(ModelIdentifier modelIdentifier)
    {
        public string Name => modelIdentifier.String;

        /// TODO Make this work for IDs too?
        public static ModelIdentifier? FromString(string modelIdentifierString)
        {
            return modelIdentifierString.Split("_", 2) switch
            {
                [var typeString, var name] => Enum.ParseOrNull<TextureType>(typeString) switch
                {
                    { } modelType => new ModelIdentifier()
                    {
                        Type = modelType,
                        IsName = true,
                        String = name,
                    },
                    null => null,
                },
                _ => null,
            };
        }

        public static ModelIdentifier Floor => TextureType.Decoration.WithName("Floor");
        public static ModelIdentifier Wallpaper => TextureType.Decoration.WithName("Wallpaper");
        public static ModelIdentifier Mailbox => TextureType.Building.WithName("Mailbox");
    }
}
