using StardewValley.Mods;

namespace AlternativeTextures.Framework.Paintables;

/// TODO Validate TextureIdent against the ModelIdentifier ??
record PaintableFromModData(ModDataDictionary modData) : IHasChoices
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    /// For things that come and go while the modData stays: crops, which keep theirs on the dirt. A texture of the
    /// previous crop then doesn't count.
    public bool OnlyForThisModel { get; init; } = false;

    /// For creatures that grow up, and buildings that get upgraded: they keep the name of what they were when they got their texture, but show the one
    /// for what they are now.
    public bool FollowsModel { get; init; } = false;

    public TextureIdentifierWithoutSeason? TextureIdentifier => LocalSkins.Get(this) is { } local ? ForNow(local) : Shown;

    public TextureIdentifierWithoutSeason? ForNow(TextureIdentifierWithoutSeason chosen) =>
        chosen.ForModel == ModelIdentifier ? chosen
        : FollowsModel ? chosen with { ForModel = ModelIdentifier }
        : OnlyForThisModel ? null
        : chosen;

    public ModDataDictionary ModData => modData;
    public TextureIdentifierWithoutSeason? Shown => Stored is { } stored ? ForNow(stored) : null;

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
