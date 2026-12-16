using StardewValley.Mods;

namespace AlternativeTextures.Framework.Paintables;

/// TODO Validate TextureIdent against the ModelIdentifier ??
record PaintableFromModData(ModDataDictionary modData) : IHasChoices
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    /// For crops, which keep their texture on the dirt: that of the one before it doesn't count
    public bool OnlyForThisModel { get; init; } = false;

    /// For creatures that grow up and buildings that get upgraded: the name is of what it was, and they show that of what it is now
    public bool FollowsModel { get; init; } = false;

    public TextureIdentifierWithoutSeason? TextureIdentifier => LocalSkins.Get(this) is { } local ? ForNow(local) : Shown;

    public TextureIdentifierWithoutSeason? ForNow(TextureIdentifierWithoutSeason chosen) =>
        chosen.ForModel == ModelIdentifier ? chosen
        : FollowsModel ? chosen with { ForModel = ModelIdentifier }
        : OnlyForThisModel ? null
        : chosen;

    /// ".Mailbox" for the mailbox, which is in the modData of its location
    public string Of { get; init; } = "";

    public ModDataDictionary ModData => modData;
    public string ChoicesKey => ModDataKeys.CHOICES + Of;
    public TextureIdentifierWithoutSeason? Shown => Stored is { } stored ? ForNow(stored) : null;

    TextureIdentifierWithoutSeason? Stored =>
        modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME + Of) is { } name
        && modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION + Of) is { } variation
            ? TextureIdentifierWithoutSeason.TryFromString(name, variation)
            : null;

    public void ApplyTexture(TextureIdentifierWithoutSeason? texture)
    {
        Write(ModDataKeys.ALTERNATIVE_TEXTURE_OWNER, texture?.Owner);
        Write(ModDataKeys.ALTERNATIVE_TEXTURE_NAME, texture?.LegacyId);
        Write(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION, texture?.Variation.ToString());

        void Write(string key, string? value)
        {
            if (value is null)
                modData.Remove(key + Of);
            else
                modData[key + Of] = value;
        }
    }
}
