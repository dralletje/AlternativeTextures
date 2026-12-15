using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Stardew.Sprites;

/// The texture a part comes from: the thing's own sheet, or the name of one of the game's textures
public static class SheetSource
{
    /// The thing's own sheet: the game's, or an alternative texture
    public const string? Own = null;

    /// Shared by everything
    public const string Cursors = "LooseSprites\\Cursors";
    public const string Cursors_1_6 = "LooseSprites\\Cursors_1_6";

    /// The small round shadow
    public const string Shadow = "LooseSprites\\shadow";

    /// For dead crops
    public const string Crops = "TileSheets\\crops";
}

/// A rectangle of a sheet, and where it goes
public sealed record SheetPart(Rectangle Source, Vector2 Position)
{
    public string? From { get; init; } = SheetSource.Own;
    public Color Color { get; init; } = Color.White;

    /// Mirrored in place
    public bool Flipped { get; init; } = false;

    public float Rotation { get; init; } = 0f;

    /// The point the part rotates around, from its own top left
    public Vector2 Pivot { get; init; } = Vector2.Zero;
}

/// Where a thing's sprites are: the game keeps many things in one texture, each starting at its own `Origin`.
public sealed record Sheet(Texture2D Texture, Point Origin = default)
{
    public Point Size => new(Texture.Width - Origin.X, Texture.Height - Origin.Y);
}

public static class DrawableWorldObjectSprite
{
    extension(DrawableWorldObject drawable)
    {
        /// `load` gives the textures that aren't the thing's own, by name
        public ISprite Sprite(Sheet own, Func<string, Texture2D> load) =>
            new Sprite(
                drawable
                    .Parts(own.Size)
                    .Select(part =>
                    {
                        var sheet = part.From is { } name ? new Sheet(load(name)) : own;
                        var source = part.Source;
                        source.Offset(sheet.Origin);
                        return SpritePart.Create(
                            new TextureSprite(sheet.Texture, source),
                            position: part.Position + part.Pivot,
                            rotation: part.Rotation,
                            color: part.Color,
                            origin: part.Pivot,
                            effects: part.Flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None
                        );
                    })
            );
    }
}
