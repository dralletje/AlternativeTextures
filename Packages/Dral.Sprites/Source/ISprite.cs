using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

/// <summary>
/// Something that can be drawn like a <see cref="Texture2D"/>.
///
/// Coordinates passed to <see cref="Draw"/> follow <see cref="SpriteBatch"/> semantics:
/// the sprite's local point <c>origin</c> is placed at <c>position</c>, then the sprite is scaled and
/// rotated around it. <see cref="SpriteEffects"/> mirror the sprite within its own bounds
/// (exactly like a texture is mirrored within its source rectangle); they do not move it.
/// </summary>
public interface ISprite : IDraw
{
    public void Draw(
        SpriteBatch spriteBatch,
        Vector2 position,
        Color color,
        float rotation,
        Vector2 origin,
        Vector2 scale,
        SpriteEffects effects,
        float depth
    );

    public int Height { get; }
    public int Width { get; }

    /// <summary>
    /// The area (in the sprite's own coordinates) this sprite draws into.
    /// Simple sprites span <c>(0, 0, Width, Height)</c>, composed sprites may start elsewhere.
    /// </summary>
    public Rectangle GetBounds() => new(0, 0, Width, Height);

    /// <summary>
    /// The area this sprite actually covers when drawn, including rotations.
    /// <see cref="GetBounds"/> is the layout box (rotation ignored, like a CSS transform),
    /// which is what drawing into a rectangle uses. Equal to it unless the sprite rotates.
    /// </summary>
    public Rectangle GetVisualBounds() => GetBounds();

    void IDraw.Draw(SpriteBatch spriteBatch, Rectangle destination)
    {
        var bounds = GetBounds();
        Draw(
            spriteBatch,
            new(destination.X, destination.Y),
            Color.White,
            0f,
            new(bounds.X, bounds.Y),
            SpriteMath.ScaleToFit(bounds, destination),
            SpriteEffects.None,
            0f
        );
    }
}

internal static class SpriteMath
{
    const float Epsilon = 1e-4f;

    /// <summary>
    /// The scale needed to stretch <paramref name="bounds"/> onto <paramref name="destination"/>.
    /// Returns <c>(0, 0)</c> for empty bounds, so an empty sprite never divides by zero.
    /// </summary>
    public static Vector2 ScaleToFit(Rectangle bounds, Rectangle destination) =>
        bounds.Width is 0 || bounds.Height is 0
            ? Vector2.Zero
            : new Vector2((float)destination.Width / bounds.Width, (float)destination.Height / bounds.Height);

    /// <summary>
    /// Smallest integer rectangle that contains the float span [min, max].
    /// Values within <see cref="Epsilon"/> of an integer are treated as that integer, so float
    /// noise (e.g. from rotating by a quarter turn) doesn't grow the bounds by a pixel.
    /// </summary>
    public static Rectangle Enclose(float minX, float minY, float maxX, float maxY)
    {
        var left = (int)MathF.Floor(minX + Epsilon);
        var top = (int)MathF.Floor(minY + Epsilon);
        var right = (int)MathF.Ceiling(maxX - Epsilon);
        var bottom = (int)MathF.Ceiling(maxY - Epsilon);
        return new Rectangle(left, top, Math.Max(right - left, 0), Math.Max(bottom - top, 0));
    }
}

public static class SpriteBatch_ISprite
{
    extension(SpriteBatch spritebatch)
    {
        /// Has destination position and scale arguments
        public void Draw(
            ISprite drawable,
            Vector2 position,
            Color color,
            float rotation,
            Vector2 origin,
            float scale,
            SpriteEffects effects,
            float layerDepth
        )
        {
            drawable.Draw(
                spritebatch,
                position,
                color,
                rotation,
                origin,
                new Vector2(scale, scale),
                effects,
                layerDepth
            );
        }

        public void Draw(
            ISprite texture,
            Vector2 position,
            Color color,
            float rotation,
            Vector2 origin,
            Vector2 scale,
            SpriteEffects effects,
            float layerDepth
        )
        {
            texture.Draw(spritebatch, position, color, rotation, origin, scale, effects, layerDepth);
        }

        /// Has destinationRectangle, so no scale.
        /// Like <see cref="SpriteBatch.Draw(Texture2D, Rectangle, Rectangle?, Color, float, Vector2, SpriteEffects, float)"/>,
        /// <paramref name="origin"/> is relative to the top left of the sprite's bounds.
        public void Draw(
            ISprite texture,
            Rectangle destinationRectangle,
            Color color,
            float rotation,
            Vector2 origin,
            SpriteEffects effects,
            float layerDepth
        )
        {
            var bounds = texture.GetBounds();
            texture.Draw(
                spritebatch,
                new Vector2(destinationRectangle.X, destinationRectangle.Y),
                color,
                rotation,
                origin + new Vector2(bounds.X, bounds.Y),
                SpriteMath.ScaleToFit(bounds, destinationRectangle),
                effects,
                layerDepth
            );
        }

        public void Draw(ISprite texture, Rectangle destinationRectangle, Color? color)
        {
            spritebatch.Draw(
                texture,
                destinationRectangle,
                color ?? Color.White,
                rotation: 0f,
                origin: Vector2.Zero,
                effects: SpriteEffects.None,
                layerDepth: 0f
            );
        }
    }
}
