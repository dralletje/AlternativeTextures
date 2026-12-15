using StardewValley.Buildings;

namespace AlternativeTextures.Framework.Paintables;

record PaintableBuilding(Building Building) : IHasChoices
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    private PaintableFromModData modDataPaintable => new(Building.modData) { ModelIdentifier = ModelIdentifier };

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

    public void ApplyTexture(TextureIdentifierWithoutSeason? maybeTexture)
    {
        if (maybeTexture is not { } texture)
        {
            modDataPaintable.ApplyTexture(null);
        }
        else if (texture.IsDefault)
        {
            /// Remembers that someone chose this
            modDataPaintable.ApplyTexture(TextureIdentifierWithoutSeason.DefaultFor(ModelIdentifier));
            /// Vanilla skins are stored as `skinId`; the "Default" entry means no skin at all.
            Building.skinId.Value = texture.Owner is AlternativeTextures.DEFAULT_OWNER ? null : texture.Owner;
        }
        else
        {
            modDataPaintable.ApplyTexture(texture);
        }

        Refresh();
        /// TODO Broadcast resetTexture to other players
    }

    public void Refresh() => Building.resetTexture();
}
