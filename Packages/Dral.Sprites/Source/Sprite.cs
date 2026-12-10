using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

public readonly record struct SpritePart(
    ISprite Drawable,
    Vector2 Position,
    float Rotation,
    Vector2 Scale,
    Color Color,
    Vector2 Origin,
    SpriteEffects Effects,
    float Depth
)
{
    public static SpritePart Create(
        ISprite drawable,
        Vector2? position = null,
        float? rotation = null,
        Vector2? scale = null,
        Color? color = null,
        Vector2? origin = null,
        SpriteEffects? effects = null,
        float? depth = null
    )
    {
        return new SpritePart(
            drawable,
            position ?? new(0, 0),
            rotation ?? 0f,
            scale ?? new(1, 1),
            color ?? Color.White,
            origin ?? new(0, 0),
            effects ?? SpriteEffects.None,
            depth ?? 0f
        );
    }
}

/// <summary>
/// A tree of sprites, each with its own transform.
/// </summary>
public record Sprite : ISprite
{
    /// Bounds are a pure function of <see cref="Parts"/>, so they are computed once whenever
    /// Parts is set (also through <c>with</c>). Because children cache their bounds too,
    /// this is linear in the size of the tree instead of exponential in its depth.
    ///
    /// Two kinds, like CSS layout vs. transforms:
    /// - <see cref="bounds"/> (layout) ignores rotation, so an animated rotation (e.g. a shaking
    ///   sapling) doesn't change the sprite's size or position when drawn into a rectangle.
    ///   The rotated sprite may overflow its layout box a little.
    /// - <see cref="visualBounds"/> includes rotation: everything that actually gets drawn.
    ///   Used where nothing may be cut off, e.g. <c>Flatten</c>.
    private readonly Rectangle bounds;
    private readonly Rectangle visualBounds;

    public ImmutableArray<SpritePart> Parts
    {
        get;
        init
        {
            field = value.IsDefault ? ImmutableArray<SpritePart>.Empty : value;
            bounds = ComputeBounds(field, includeRotation: false);
            visualBounds = ComputeBounds(field, includeRotation: true);
        }
    }

    public Sprite(ImmutableArray<SpritePart> Parts)
    {
        this.Parts = Parts;
    }

    public Sprite(IEnumerable<SpritePart> parts)
        : this(parts.ToImmutableArray()) { }

    public Sprite(ISprite drawable)
        : this(ImmutableArray.Create(SpritePart.Create(drawable))) { }

    public Sprite(IEnumerable<ISprite> values)
        : this(values.Select(v => SpritePart.Create(v)).ToImmutableArray()) { }

    public void Deconstruct(out ImmutableArray<SpritePart> Parts) => Parts = this.Parts;

    ///////////////////////////////////////////////

    public Sprite Translate(Vector2 offset) =>
        new(Parts.Select(p => p with { Position = p.Position + offset }).ToImmutableArray());

    public Sprite Scale(Vector2 scale, Vector2 origin) =>
        new(
            Parts
                .Select(p => p with { Position = ((p.Position - origin) * scale) + origin, Scale = p.Scale * scale })
                .ToImmutableArray()
        );

    /// Rotate around <paramref name="origin"/>.
    ///
    /// Each part is re-expressed as "placed at the pivot, rotating around the pivot in its own
    /// coordinates" instead of moving its position along a circle. Drawing is identical either way,
    /// but this way the layout bounds (which ignore rotation, see <see cref="GetBounds"/>) don't
    /// move or change size, so e.g. a shaking sapling stays put in its layout box.
    public Sprite Rotate(float angle, Vector2 origin)
    {
        return new(
            Parts
                .Select(p =>
                {
                    /// The part draws as `Position + R(Rotation)((c - Origin) * Scale)`.
                    /// Moving Position to the pivot means shifting Origin by the old offset,
                    /// expressed in the part's own (unrotated, unscaled) coordinates.
                    if (p.Scale.X == 0f || p.Scale.Y == 0f)
                        return RotatePartPosition(p, angle, origin);

                    var (sin, cos) = MathF.SinCos(-p.Rotation);
                    var offset = p.Position - origin;
                    var localOffset = new Vector2((offset.X * cos) - (offset.Y * sin), (offset.X * sin) + (offset.Y * cos));
                    return p with
                    {
                        Position = origin,
                        Origin = p.Origin - (localOffset / p.Scale),
                        Rotation = p.Rotation + angle,
                    };
                })
                .ToImmutableArray()
        );
    }

    /// Fallback for degenerate (zero) scales: rotate the part's position around the pivot.
    static SpritePart RotatePartPosition(SpritePart p, float angle, Vector2 origin)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return p with
        {
            Position = new(
                ((p.Position.X - origin.X) * cos) - ((p.Position.Y - origin.Y) * sin) + origin.X,
                ((p.Position.X - origin.X) * sin) + ((p.Position.Y - origin.Y) * cos) + origin.Y
            ),
            Rotation = p.Rotation + angle,
        };
    }

    public Sprite MultiplyColor(Color color) =>
        new(
            Parts.Select(p => p with { Color = new Color(p.Color.ToVector4() * color.ToVector4()) }).ToImmutableArray()
        );

    public Sprite AddDepth(float depthOffset) =>
        new(Parts.Select(p => p with { Depth = p.Depth + depthOffset }).ToImmutableArray());

    /// Mirror the sprite around <paramref name="origin"/>.
    public Sprite Flip(SpriteEffects effect, Vector2 origin)
    {
        var flipX = effect.HasFlag(SpriteEffects.FlipHorizontally);
        var flipY = effect.HasFlag(SpriteEffects.FlipVertically);
        return new(
            Parts
                .Select(p =>
                {
                    var childBounds = p.Drawable.GetBounds();
                    return p with
                    {
                        Effects = p.Effects ^ effect,
                        Rotation = flipX ^ flipY ? -p.Rotation : p.Rotation,
                        Position = new(
                            flipX ? origin.X - (p.Position.X - origin.X) : p.Position.X,
                            flipY ? origin.Y - (p.Position.Y - origin.Y) : p.Position.Y
                        ),
                        /// Children flip within their own bounds, so mirror the origin to mirror the
                        /// child itself around the part position.
                        Origin = new(
                            flipX ? childBounds.Left + childBounds.Right - p.Origin.X : p.Origin.X,
                            flipY ? childBounds.Top + childBounds.Bottom - p.Origin.Y : p.Origin.Y
                        ),
                    };
                })
                .ToImmutableArray()
        );
    }

    private static Rectangle ComputeBounds(ImmutableArray<SpritePart> parts, bool includeRotation)
    {
        if (parts.Length == 0)
            return Rectangle.Empty;

        float minX = float.MaxValue,
            minY = float.MaxValue,
            maxX = float.MinValue,
            maxY = float.MinValue;
        foreach (var p in parts)
        {
            var childBounds = includeRotation ? p.Drawable.GetVisualBounds() : p.Drawable.GetBounds();
            var rotation = includeRotation ? p.Rotation : 0f;
            var (sin, cos) = MathF.SinCos(rotation);

            /// Transform the corners of the child's bounds the same way Draw does
            /// (without the rotation for layout bounds)
            Span<Vector2> corners =
            [
                new(childBounds.Left, childBounds.Top),
                new(childBounds.Right, childBounds.Top),
                new(childBounds.Left, childBounds.Bottom),
                new(childBounds.Right, childBounds.Bottom),
            ];
            foreach (var corner in corners)
            {
                var rel = (corner - p.Origin) * p.Scale;
                var point =
                    rotation == 0f
                        ? p.Position + rel
                        : p.Position + new Vector2((rel.X * cos) - (rel.Y * sin), (rel.X * sin) + (rel.Y * cos));

                minX = MathF.Min(minX, point.X);
                minY = MathF.Min(minY, point.Y);
                maxX = MathF.Max(maxX, point.X);
                maxY = MathF.Max(maxY, point.Y);
            }
        }
        return SpriteMath.Enclose(minX, minY, maxX, maxY);
    }

    public virtual Rectangle GetBounds() => bounds;

    public virtual Rectangle GetVisualBounds() => visualBounds;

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
        var invertRot = flipX ^ flipY;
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
            var finalRot = (invertRot ? -p.Rotation : p.Rotation) + rotation;

            // Origin mirroring: the child flips within its own bounds, which need not start at 0
            var childBounds = p.Drawable.GetBounds();
            Vector2 finalOrigin = new Vector2(
                flipX ? childBounds.Left + childBounds.Right - p.Origin.X : p.Origin.X,
                flipY ? childBounds.Top + childBounds.Bottom - p.Origin.Y : p.Origin.Y
            );

            p.Drawable.Draw(
                spriteBatch,
                finalPos,
                new Color(p.Color.ToVector4() * color.ToVector4()),
                finalRot,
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
    public virtual Sprite ProjectTo(Rectangle destination)
    {
        var bounds = GetBounds();
        return this.Translate(new(-bounds.X, -bounds.Y))
            .Scale(SpriteMath.ScaleToFit(bounds, destination), Vector2.Zero)
            .Translate(new(destination.X, destination.Y));
    }
}
