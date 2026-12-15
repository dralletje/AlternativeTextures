using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Stardew.Sprites;

/// The texture a part comes from
public enum SheetSource
{
    /// The thing's own sheet: the game's, or an alternative texture
    Own,

    /// LooseSprites/Cursors, shared by everything
    Cursors,

    /// LooseSprites/Cursors_1_6, shared by everything
    Cursors_1_6,

    /// LooseSprites/shadow, the small round shadow
    Shadow,

    /// TileSheets/crops, for dead crops
    Crops,
}

/// A rectangle of a sheet, and where it goes
public sealed record SheetPart(Rectangle Source, Vector2 Position)
{
    public SheetSource From { get; init; } = SheetSource.Own;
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
        /// `shared` gives the textures that aren't the thing's own
        public ISprite Sprite(Sheet own, Func<SheetSource, Texture2D> shared) =>
            new Sprite(
                drawable
                    .Parts(own.Size)
                    .Select(part =>
                    {
                        var sheet = part.From is SheetSource.Own ? own : new Sheet(shared(part.From));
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
