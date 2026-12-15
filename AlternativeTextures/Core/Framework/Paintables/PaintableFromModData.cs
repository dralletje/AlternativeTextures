using StardewValley.Mods;

namespace AlternativeTextures.Framework.Paintables;

/// TODO Validate TextureIdent against the ModelIdentifier ??
record PaintableFromModData(ModDataDictionary modData) : IPaintable
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    /// For things that come and go while the modData stays: crops, which keep theirs on the dirt. A texture of the
    /// previous crop then doesn't count.
    public bool OnlyForThisModel { get; init; } = false;

    public TextureIdentifierWithoutSeason? TextureIdentifier =>
        Stored is { } stored && OnlyForThisModel && stored.ForModel != ModelIdentifier ? null : Stored;

    TextureIdentifierWithoutSeason? Stored =>
        (
            modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME) is { } name
            && modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION) is { } variation
                ? TextureIdentifierWithoutSeason.TryFromString(name, variation)
                : null
        );

    public void ApplyTexture(TextureIdentifierWithoutSeason? maybeTexture)
    {
        if (maybeTexture is { } texture)
        {
            modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER] = texture.Owner;
            modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = texture.LegacyId;
            modData[ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION] = texture.Variation.ToString();
        }
        else
        {
            modData.Remove(ModDataKeys.ALTERNATIVE_TEXTURE_OWNER);
            modData.Remove(ModDataKeys.ALTERNATIVE_TEXTURE_NAME);
            modData.Remove(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION);
        }
    }
}
