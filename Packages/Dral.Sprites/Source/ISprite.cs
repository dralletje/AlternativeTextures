using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

/// Something that can be drawn like a texture: its point `origin` goes to `position`, and it's scaled and rotated around that.
/// Effects mirror it within its own bounds, so they never move it.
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

    /// Where it draws, in its own coordinates. This is what fits in a rectangle, so it ignores rotation, like in CSS.
    /// A composed sprite can start somewhere else than at 0.
    public Rectangle GetBounds() => new(0, 0, Width, Height);

    /// Like GetBounds, but with rotation: everything that's drawn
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

    /// 0 when there's nothing to stretch
    public static Vector2 ScaleToFit(Rectangle bounds, Rectangle destination) =>
        bounds.Width is 0 || bounds.Height is 0
            ? Vector2.Zero
            : new Vector2((float)destination.Width / bounds.Width, (float)destination.Height / bounds.Height);

    /// The smallest rectangle around these. What's almost a whole number counts as one, or rotating could add a pixel.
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

        /// Like in SpriteBatch, `origin` is from the top left of the sprite's bounds here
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
