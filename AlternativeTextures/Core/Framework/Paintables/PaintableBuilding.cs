using StardewValley.Buildings;

namespace AlternativeTextures.Framework.Paintables;

record PaintableBuilding(Building Building) : IHasChoices
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    private PaintableFromModData modDataPaintable => new(Building.modData) { ModelIdentifier = ModelIdentifier, FollowsModel = true };

    public StardewValley.Mods.ModDataDictionary ModData => Building.modData;
    public TextureIdentifierWithoutSeason? Shown => modDataPaintable.Shown;

    /// The game's own skins can also be changed by others (Robin), so those are always read from the building itself
    public TextureIdentifierWithoutSeason? TextureIdentifier =>
        (modDataPaintable.TextureIdentifier, Building.skinId.Value) switch
        {
            ({ IsDefault: false } texture, _) => texture,
            (_, { Length: > 0 } skin) => new(skin, ModelIdentifier, -1),
            (var chosen, _) => chosen,
        };

    public void ApplyTexture(TextureIdentifierWithoutSeason? texture)
    {
        /// Default is written too: it remembers that someone chose this
        modDataPaintable.ApplyTexture(texture is { IsDefault: true } ? TextureIdentifierWithoutSeason.DefaultFor(ModelIdentifier) : texture);
        if (texture is { IsDefault: true })
            Building.skinId.Value = texture.Owner is AlternativeTextures.DEFAULT_OWNER ? null : texture.Owner;
        Refresh();
    }

    public void Refresh() => Building.resetTexture();
}
