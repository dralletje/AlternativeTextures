using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

public record TextureSprite(Texture2D Texture, Rectangle SourceRect) : ISprite
{
    public TextureSprite(Texture2D Texture)
        : this(Texture, Texture.Bounds) { }

    public void Draw(
        SpriteBatch spriteBatch,
        Vector2 position,
        Color color,
        float rotation,
        Vector2 origin,
        Vector2 scale,
        SpriteEffects effects,
        float depth
    )
    {
        spriteBatch.Draw(Texture, position, SourceRect, color, rotation, origin, scale, effects, depth);
    }

    /// Computed from <see cref="SourceRect"/>, so these stay correct after <c>with { SourceRect = ... }</c>.
    public int Height => SourceRect.Height;
    public int Width => SourceRect.Width;

    public Rectangle GetBounds() => new(0, 0, Width, Height);

    [return: NotNullIfNotNull(nameof(w))]
    public static implicit operator ClippableSprite?(TextureSprite? w) =>
        w is null ? null : new ClippableSprite(w.Texture).Clip(w.SourceRect);
}

public static class Texture2D_TextureSprite
{
    extension(Texture2D texture)
    {
        public TextureSprite Clip(Rectangle clipRect) => new(texture, clipRect);
    }
}

public static class TextureSprite_ClippableSprite
{
    extension(TextureSprite texture)
    {
        public ClippableSprite ToClippableSprite() => new ClippableSprite(texture.Texture).Clip(texture.SourceRect);

        /// TODO This can return a TextureSprite (but why is that usefull?)
        public ClippableSprite Clip(Rectangle clipRect) => texture.ToClippableSprite().Clip(clipRect);

        public Sprite Rotate(float angle, Vector2 origin) => texture.ToClippableSprite().Rotate(angle, origin);

        public ClippableSprite Translate(Vector2 offset) => texture.ToClippableSprite().Translate(offset);

        public ClippableSprite Scale(Vector2 scale, Vector2 origin) => texture.ToClippableSprite().Scale(scale, origin);

        public ClippableSprite MultiplyColor(Color color) => texture.ToClippableSprite().MultiplyColor(color);

        public ClippableSprite AddDepth(float depthOffset) => texture.ToClippableSprite().AddDepth(depthOffset);

        public ClippableSprite ProjectTo(Rectangle destination) => texture.ToClippableSprite().ProjectTo(destination);

        public ClippableSprite Flip(SpriteEffects effect, Vector2 origin) =>
            texture.ToClippableSprite().Flip(effect, origin);
    }
}
