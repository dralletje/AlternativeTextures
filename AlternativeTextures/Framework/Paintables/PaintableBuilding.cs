using StardewValley.Buildings;

namespace AlternativeTextures.Framework.Paintables;

record PaintableBuilding(Building Building) : IPaintable
{
    public required ModelIdentifier ModelIdentifier { get; init; }

    private PaintableFromModData modDataPaintable => new(Building.modData) { ModelIdentifier = ModelIdentifier };

    public TextureIdentifierWithoutSeason? TextureIdentifier =>
        modDataPaintable.TextureIdentifier is { } textureIdentifier
            ? textureIdentifier
            : new(
                string.IsNullOrEmpty(Building.skinId.Value) ? AlternativeTextures.DEFAULT_OWNER : Building.skinId.Value,
                ModelIdentifier,
                -1
            );

    public void ApplyTexture(TextureIdentifierWithoutSeason? maybeTexture)
    {
        if (maybeTexture is not { } texture)
        {
            modDataPaintable.ApplyTexture(null);
        }
        else if (texture.IsDefault)
        {
            modDataPaintable.ApplyTexture(null);
            /// Vanilla skins are stored as `skinId`; the "Default" entry means no skin at all.
            Building.skinId.Value = texture.Owner is AlternativeTextures.DEFAULT_OWNER ? null : texture.Owner;
        }
        else
        {
            modDataPaintable.ApplyTexture(texture);
        }

        Building.resetTexture();
        /// TODO Broadcast resetTexture to other players
    }
}
