using StardewValley;

namespace AlternativeTextures.Framework.Paintables;

/// TODO Validate TextureIdent against the ModelIdentifier ??
record MailboxPaintable(GameLocation Location) : IHasChoices
{
    const string TEXTURE_NAME_KEY = "AlternativeTextureName.Mailbox";
    const string TEXTURE_VARIATION_KEY = "AlternativeTextureVariation.Mailbox";
    const string TEXTURE_OWNER_KEY = "AlternativeTextureOwner.Mailbox";

    public ModelIdentifier ModelIdentifier { get; } = ModelIdentifier.Mailbox;

    public StardewValley.Mods.ModDataDictionary ModData => Location.modData;
    public string ChoicesKey => $"{ModDataKeys.CHOICES}.Mailbox";
    public TextureIdentifierWithoutSeason? TextureIdentifier => LocalSkins.Get(this) ?? Shown;

    public TextureIdentifierWithoutSeason? Shown =>
        (
            Location.modData.GetValueOrNull(TEXTURE_NAME_KEY) is { } name
            && Location.modData.GetValueOrNull(TEXTURE_VARIATION_KEY) is { } variation
                ? TextureIdentifierWithoutSeason.TryFromString(name, variation)
                : null
        );

    public void ApplyTexture(TextureIdentifierWithoutSeason? maybeTexture)
    {
        if (maybeTexture is { } texture)
        {
            Location.modData[TEXTURE_OWNER_KEY] = texture.Owner;
            Location.modData[TEXTURE_NAME_KEY] = texture.LegacyId;
            Location.modData[TEXTURE_VARIATION_KEY] = texture.Variation.ToString();
        }
        else
        {
            Location.modData.Remove(TEXTURE_OWNER_KEY);
            Location.modData.Remove(TEXTURE_NAME_KEY);
            Location.modData.Remove(TEXTURE_VARIATION_KEY);
        }
    }
}
