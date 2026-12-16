using StardewValley.Locations;

namespace AlternativeTextures.Framework.Paintables;

/// The game keeps what a room has, by name and number. There's always something, so no choice is the first one.
abstract record DecorationPaintable(ModelIdentifier ModelIdentifier) : IPaintable
{
    protected abstract DecorationIdentifier? Current { get; set; }

    public TextureIdentifierWithoutSeason? TextureIdentifier =>
        Current switch
        {
            { Name: null or "", Variant: var number } => new(AlternativeTextures.DEFAULT_OWNER, ModelIdentifier, number),
            { Name: var name } => DecorationIdHelper.TryFromString(name, ModelIdentifier),
            null => null,
        };

    public void ApplyTexture(TextureIdentifierWithoutSeason? texture) =>
        Current = texture switch
        {
            null or { IsDefault: true, Variation: -1 } => new(null, 0),
            { IsDefault: true } => new(null, texture.Variation),
            _ => new(DecorationIdHelper.ToString(texture), 0),
        };
}

record WallpaperDecorationPaintable(DecoratableLocation Location, string RoomId) : DecorationPaintable(ModelIdentifier.Wallpaper)
{
    protected override DecorationIdentifier? Current
    {
        get => Location.GetWallpaper(RoomId);
        set => Location.SetWallpaper(value!, RoomId);
    }
}

record FloorDecorationPaintable(DecoratableLocation Location, string RoomId) : DecorationPaintable(ModelIdentifier.Floor)
{
    protected override DecorationIdentifier? Current
    {
        get => Location.GetFloor(RoomId);
        set => Location.SetFloor(value!, RoomId);
    }
}
