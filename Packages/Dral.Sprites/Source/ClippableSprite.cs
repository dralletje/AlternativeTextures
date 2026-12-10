using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

public readonly record struct ClippableSpritePart(
    Texture2D Texture,
    Rectangle? SourceRect,
    Vector2 Position,
    Vector2 Scale,
    Color Color,
    Vector2 Origin,
    SpriteEffects Effects,
    float Depth
)
{
    public static ClippableSpritePart Create(
        Texture2D texture,
        Rectangle? sourceRect = null,
        Vector2? position = null,
        Vector2? scale = null,
        Color? color = null,
        Vector2? origin = null,
        SpriteEffects? effects = null,
        float? depth = null
    )
    {
        return new ClippableSpritePart(
            texture,
            sourceRect ?? texture.Bounds,
            position ?? new(0, 0),
            scale ?? new(1, 1),
            color ?? Color.White,
            origin ?? new(0, 0),
            effects ?? SpriteEffects.None,
            depth ?? 0f
        );
    }

    internal Rectangle Source => SourceRect ?? new Rectangle(0, 0, Texture.Width, Texture.Height);
}

/// <summary>
/// A flat list of texture parts, which (unlike <see cref="Sprite"/>) can be clipped,
/// because none of the parts are rotated.
/// </summary>
public record ClippableSprite : ISprite
{
    /// Bounds are a pure function of <see cref="Parts"/>, so they are computed once whenever
    /// Parts is set (also through <c>with</c>), which keeps record equality meaningful.
    private readonly Rectangle bounds;

    public ImmutableArray<ClippableSpritePart> Parts
    {
        get;
        init
        {
            field = value.IsDefault ? ImmutableArray<ClippableSpritePart>.Empty : value;
            bounds = ComputeBounds(field);
        }
    }

    public ClippableSprite(ImmutableArray<ClippableSpritePart> Parts)
    {
        this.Parts = Parts;
    }

    public static ClippableSprite Create(ReadOnlySpan<ClippableSprite> values) => new(values);

    public ClippableSprite(ReadOnlySpan<ClippableSprite> values)
        : this(Helpers.Combine(values)) { }

    public ClippableSprite(IEnumerable<ClippableSprite> values)
        : this(Helpers.Combine(values)) { }

    public ClippableSprite(Texture2D texture)
        : this(ImmutableArray.Create(ClippableSpritePart.Create(texture))) { }

    public void Deconstruct(out ImmutableArray<ClippableSpritePart> Parts) => Parts = this.Parts;

    ///////////////////////////////////////////////

    /// <summary>
    /// Keep only what falls inside <paramref name="clipRect"/>, with the result positioned
    /// relative to the top left of <paramref name="clipRect"/>.
    /// Texture pixels that are partially inside the clip are kept whole
    /// (the left/top edge is floored and the right/bottom edge is ceiled).
    /// Flipped parts (<see cref="ClippableSpritePart.Effects"/>) are handled.
    /// Assumes positive part scales: parts with a zero scale are dropped.
    /// </summary>
    public ClippableSprite Clip(Rectangle clipRect)
    {
        var newParts = ImmutableArray.CreateBuilder<ClippableSpritePart>(Parts.Length);
        foreach (var p in Parts)
        {
            if (p.Scale.X == 0 || p.Scale.Y == 0)
                continue;

            var src = p.Source;
            var topLeft = p.Position - (p.Origin * p.Scale);

            var (localX, localW) = ClipAxis(
                clipRect.Left,
                clipRect.Right,
                topLeft.X,
                p.Scale.X,
                src.X,
                src.Width,
                p.Effects.HasFlag(SpriteEffects.FlipHorizontally)
            );
            var (localY, localH) = ClipAxis(
                clipRect.Top,
                clipRect.Bottom,
                topLeft.Y,
                p.Scale.Y,
                src.Y,
                src.Height,
                p.Effects.HasFlag(SpriteEffects.FlipVertically)
            );

            var inter = Rectangle.Intersect(src, new Rectangle(localX, localY, localW, localH));
            if (inter.Width <= 0 || inter.Height <= 0)
                continue;

            /// Where the kept source pixels end up on screen, relative to the old top left (in source pixels).
            /// A flipped texture draws its right-most source pixel on the left.
            var offsetX = p.Effects.HasFlag(SpriteEffects.FlipHorizontally)
                ? src.Right - inter.Right
                : inter.X - src.X;
            var offsetY = p.Effects.HasFlag(SpriteEffects.FlipVertically)
                ? src.Bottom - inter.Bottom
                : inter.Y - src.Y;

            var newPos =
                topLeft
                + new Vector2(offsetX * p.Scale.X, offsetY * p.Scale.Y)
                + (p.Origin * p.Scale)
                - new Vector2(clipRect.X, clipRect.Y);
            newParts.Add(p with { SourceRect = inter, Position = newPos });
        }
        return new(newParts.ToImmutable());
    }

    /// Returns the (source space) start and length of the clip along one axis.
    private static (int start, int length) ClipAxis(
        int clipStart,
        int clipEnd,
        float topLeft,
        float scale,
        int srcStart,
        int srcLength,
        bool flipped
    )
    {
        var a = (clipStart - topLeft) / scale;
        var b = (clipEnd - topLeft) / scale;
        var from = (int)MathF.Floor(MathF.Min(a, b));
        var to = (int)MathF.Ceiling(MathF.Max(a, b));

        return flipped ? (srcStart + srcLength - to, to - from) : (srcStart + from, to - from);
    }

    /////////////////////////////////////////////////

    public Sprite Rotate(float angle, Vector2 origin) => new Sprite(this).Rotate(angle, origin);

    /////////////////////////////////////////////////

    public ClippableSprite Translate(Vector2 offset) =>
        new(Parts.Select(p => p with { Position = p.Position + offset }).ToImmutableArray());

    public ClippableSprite Scale(Vector2 scale, Vector2 origin) =>
        new(
            Parts
                .Select(p => p with { Position = ((p.Position - origin) * scale) + origin, Scale = p.Scale * scale })
                .ToImmutableArray()
        );

    public ClippableSprite MultiplyColor(Color color) =>
        new(
            Parts.Select(p => p with { Color = new Color(p.Color.ToVector4() * color.ToVector4()) }).ToImmutableArray()
        );

    public ClippableSprite AddDepth(float depthOffset) =>
        new(Parts.Select(p => p with { Depth = p.Depth + depthOffset }).ToImmutableArray());

    /// Mirror the sprite around <paramref name="origin"/>.
    public ClippableSprite Flip(SpriteEffects effect, Vector2 origin)
    {
        var flipX = effect.HasFlag(SpriteEffects.FlipHorizontally);
        var flipY = effect.HasFlag(SpriteEffects.FlipVertically);
        return new(
            Parts
                .Select(p =>
                {
                    var src = p.Source;
                    return p with
                    {
                        Effects = p.Effects ^ effect,
                        Position = new(
                            flipX ? origin.X - (p.Position.X - origin.X) : p.Position.X,
                            flipY ? origin.Y - (p.Position.Y - origin.Y) : p.Position.Y
                        ),
                        /// SpriteBatch keeps the quad in place when flipping, so mirror the
                        /// texture origin to mirror the quad itself around the part position.
                        Origin = new(
                            flipX ? src.Width - p.Origin.X : p.Origin.X,
                            flipY ? src.Height - p.Origin.Y : p.Origin.Y
                        ),
                    };
                })
                .ToImmutableArray()
        );
    }

    private static Rectangle ComputeBounds(ImmutableArray<ClippableSpritePart> parts)
    {
        if (parts.Length == 0)
            return Rectangle.Empty;

        float minX = float.MaxValue,
            minY = float.MaxValue,
            maxX = float.MinValue,
            maxY = float.MinValue;
        foreach (var p in parts)
        {
            var src = p.Source;
            var left = p.Position.X - (p.Origin.X * p.Scale.X);
            var top = p.Position.Y - (p.Origin.Y * p.Scale.Y);
            var right = left + (src.Width * p.Scale.X);
            var bottom = top + (src.Height * p.Scale.Y);

            minX = MathF.Min(minX, MathF.Min(left, right));
            minY = MathF.Min(minY, MathF.Min(top, bottom));
            maxX = MathF.Max(maxX, MathF.Max(left, right));
            maxY = MathF.Max(maxY, MathF.Max(top, bottom));
        }
        return SpriteMath.Enclose(minX, minY, maxX, maxY);
    }

    public virtual Rectangle GetBounds() => bounds;

    public int Height => GetBounds().Height;
    public int Width => GetBounds().Width;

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
        var flipX = effects.HasFlag(SpriteEffects.FlipHorizontally);
        var flipY = effects.HasFlag(SpriteEffects.FlipVertically);
        var bounds = GetBounds();

        var (sinGrp, cosGrp) = MathF.SinCos(rotation);

        foreach (var p in Parts)
        {
            /// Flipping mirrors within our own bounds, like SpriteBatch does within a source rectangle
            var partPosition = new Vector2(
                flipX ? bounds.Left + bounds.Right - p.Position.X : p.Position.X,
                flipY ? bounds.Top + bounds.Bottom - p.Position.Y : p.Position.Y
            );
            var relPos = (partPosition - origin) * scale;

            var rotatedRelPos = relPos;
            if (rotation != 0f)
            {
                rotatedRelPos = new Vector2(
                    (relPos.X * cosGrp) - (relPos.Y * sinGrp),
                    (relPos.X * sinGrp) + (relPos.Y * cosGrp)
                );
            }

            var finalPos = rotatedRelPos + position;

            // Origin mirroring: SpriteBatch keeps the quad in place when flipping
            var src = p.Source;
            Vector2 finalOrigin = new Vector2(
                flipX ? src.Width - p.Origin.X : p.Origin.X,
                flipY ? src.Height - p.Origin.Y : p.Origin.Y
            );

            spriteBatch.Draw(
                p.Texture,
                finalPos,
                p.SourceRect,
                new Color(p.Color.ToVector4() * color.ToVector4()),
                rotation,
                finalOrigin,
                p.Scale * scale,
                p.Effects ^ effects,
                p.Depth + depth
            );
        }
    }

    /// <summary>
    /// Move and stretch this sprite so that its bounds exactly cover <paramref name="destination"/>.
    /// </summary>
    public ClippableSprite ProjectTo(Rectangle destination)
    {
        var bounds = GetBounds();
        return this.Translate(new(-bounds.X, -bounds.Y))
            .Scale(SpriteMath.ScaleToFit(bounds, destination), Vector2.Zero)
            .Translate(new(destination.X, destination.Y));
    }
}

file static class Helpers
{
    internal static ImmutableArray<ClippableSpritePart> Combine(ReadOnlySpan<ClippableSprite> values)
    {
        var size = 0;
        foreach (var x in values)
            size += x.Parts.Length;

        var builder = ImmutableArray.CreateBuilder<ClippableSpritePart>(size);

        foreach (var x in values)
            builder.AddRange(x.Parts);

        return builder.MoveToImmutable();
    }

    internal static ImmutableArray<ClippableSpritePart> Combine(IEnumerable<ClippableSprite> values)
    {
        var builder = ImmutableArray.CreateBuilder<ClippableSpritePart>();
        foreach (var x in values)
            builder.AddRange(x.Parts);
        return builder.ToImmutable();
    }
}
