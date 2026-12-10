using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites.Tests;

/// A Texture2D needs a GraphicsDevice, which we don't have in tests.
/// The sprite math only needs the size, so fake one.
static class FakeTexture
{
    public static Texture2D Create(int width, int height)
    {
        var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        Set(texture, "width", width);
        Set(texture, "height", height);
        return texture;
    }

    static void Set(Texture2D texture, string field, int value) =>
        typeof(Texture2D)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!
            .SetValue(texture, value);
}

public class PaddingTests
{
    [Fact]
    public void All()
    {
        var padding = new Padding(all: 3);
        Assert.Equal((3, 3, 3, 3), (padding.Left, padding.Right, padding.Top, padding.Bottom));
    }

    [Fact]
    public void HorizontalIsLeftAndRight()
    {
        var padding = new Padding(horizontal: 1, vertical: 2);
        Assert.Equal((1, 1), (padding.Left, padding.Right));
        Assert.Equal((2, 2), (padding.Top, padding.Bottom));
    }

    [Fact]
    public void VerticalOnlyIsTopAndBottom()
    {
        var padding = new Padding(vertical: 16);
        Assert.Equal((0, 0, 16, 16), (padding.Left, padding.Right, padding.Top, padding.Bottom));
    }

    [Fact]
    public void Sides()
    {
        var padding = new Padding(left: 1, right: 2, top: 3, bottom: 4);
        Assert.Equal((1, 2, 3, 4), (padding.Left, padding.Right, padding.Top, padding.Bottom));
    }

    [Fact]
    public void Operators()
    {
        var a = new Padding(left: 1, right: 2, top: 3, bottom: 4);
        Assert.Equal(new Padding(left: 2, right: 4, top: 6, bottom: 8), a * 2);
        Assert.Equal(new Padding(left: 2, right: 4, top: 6, bottom: 8), a + a);
        Assert.Equal(new Padding(), a - a);
    }

    [Fact]
    public void RectangleMinusPadding()
    {
        var rectangle = new Rectangle(x: 100, y: 100, width: 100, height: 100);
        var result = rectangle - (new Padding(all: 10) { Left = 20 });
        Assert.Equal(new Rectangle(120, 110, 70, 80), result);
    }

    [Fact]
    public void RectangleMinusVerticalPadding()
    {
        var rectangle = new Rectangle(x: 0, y: 0, width: 48, height: 200);
        Assert.Equal(new Rectangle(0, 16, 48, 168), rectangle - new Padding(vertical: 16));
    }

    [Fact]
    public void RectanglePlusPadding()
    {
        var rectangle = new Rectangle(x: 10, y: 10, width: 10, height: 10);
        Assert.Equal(new Rectangle(9, 8, 13, 15), rectangle + new Padding(left: 1, right: 2, top: 2, bottom: 3));
    }

    [Fact]
    public void RectangleMinusTooMuchPaddingCollapsesToTheCenter()
    {
        var rectangle = new Rectangle(x: 0, y: 0, width: 10, height: 10);
        var result = rectangle - new Padding(all: 20);
        Assert.Equal(new Rectangle(5, 5, 0, 0), result);
    }
}

public class TextureSpriteTests
{
    [Fact]
    public void SizeFollowsSourceRectAfterWith()
    {
        var sprite = new TextureSprite(FakeTexture.Create(64, 64), new Rectangle(0, 0, 16, 16));
        var resized = sprite with { SourceRect = new Rectangle(0, 0, 8, 32) };

        Assert.Equal((16, 16), (sprite.Width, sprite.Height));
        Assert.Equal((8, 32), (resized.Width, resized.Height));
    }

    [Fact]
    public void ToClippableSpriteKeepsSize()
    {
        var sprite = new TextureSprite(FakeTexture.Create(64, 64), new Rectangle(16, 32, 16, 8));
        ClippableSprite clippable = sprite;
        Assert.Equal(new Rectangle(0, 0, 16, 8), clippable.GetBounds());
        Assert.Equal(new Rectangle(16, 32, 16, 8), Assert.Single(clippable.Parts).SourceRect);
    }
}

public class ClipTests
{
    static readonly Texture2D Texture = FakeTexture.Create(64, 64);

    static ClippableSprite Part(
        Rectangle source,
        Vector2 position = default,
        float scale = 1f,
        SpriteEffects effects = SpriteEffects.None
    ) =>
        new(
            ImmutableArray.Create(
                ClippableSpritePart.Create(
                    Texture,
                    sourceRect: source,
                    position: position,
                    scale: new(scale, scale),
                    effects: effects
                )
            )
        );

    [Fact]
    public void IntegerClip()
    {
        var clipped = Part(new(0, 0, 16, 16)).Clip(new Rectangle(4, 2, 8, 8));
        var part = Assert.Single(clipped.Parts);
        Assert.Equal(new Rectangle(4, 2, 8, 8), part.SourceRect);
        Assert.Equal(Vector2.Zero, part.Position);
    }

    [Fact]
    public void ScaledClipKeepsPartiallyCoveredPixels()
    {
        /// 16px texture drawn at 1.5x (24px). Screen 0..4 covers source 0..2.67, so 3 source pixels.
        var clipped = Part(new(0, 0, 16, 16), scale: 1.5f).Clip(new Rectangle(0, 0, 4, 4));
        Assert.Equal(new Rectangle(0, 0, 3, 3), Assert.Single(clipped.Parts).SourceRect);
    }

    [Fact]
    public void ScaledClipFloorsTheLeftEdgeAndCeilsTheRightEdge()
    {
        /// Screen 5..9 covers source 3.33..6, so source pixels 3, 4 and 5 (truncating x and width separately lost pixel 5)
        var clipped = Part(new(0, 0, 16, 16), scale: 1.5f).Clip(new Rectangle(5, 5, 4, 4));
        var part = Assert.Single(clipped.Parts);
        Assert.Equal(new Rectangle(3, 3, 3, 3), part.SourceRect);
        /// Source pixel 3 starts at screen 4.5, which is -0.5 relative to the clip
        Assert.Equal(new Vector2(-0.5f, -0.5f), part.Position);
    }

    [Fact]
    public void ClipOutsideDropsThePart()
    {
        Assert.Empty(Part(new(0, 0, 16, 16)).Clip(new Rectangle(100, 100, 4, 4)).Parts);
    }

    [Fact]
    public void ClipOfFlippedPartUsesMirroredSource()
    {
        /// Flipped horizontally, the left 4 screen pixels show the right 4 source pixels
        var clipped = Part(new(0, 0, 16, 16), effects: SpriteEffects.FlipHorizontally)
            .Clip(new Rectangle(0, 0, 4, 16));
        var part = Assert.Single(clipped.Parts);
        Assert.Equal(new Rectangle(12, 0, 4, 16), part.SourceRect);
        Assert.Equal(Vector2.Zero, part.Position);
        Assert.Equal(SpriteEffects.FlipHorizontally, part.Effects);
    }

    [Fact]
    public void ClipOfFlippedPartRightSide()
    {
        var clipped = Part(new(0, 0, 16, 16), effects: SpriteEffects.FlipVertically)
            .Clip(new Rectangle(0, 12, 16, 4));
        var part = Assert.Single(clipped.Parts);
        Assert.Equal(new Rectangle(0, 0, 16, 4), part.SourceRect);
        Assert.Equal(Vector2.Zero, part.Position);
    }
}

public class BoundsTests
{
    static readonly Texture2D Texture = FakeTexture.Create(64, 64);

    static ClippableSprite Part(Rectangle source, Vector2 position, Vector2? origin = null) =>
        new(
            ImmutableArray.Create(
                ClippableSpritePart.Create(Texture, sourceRect: source, position: position, origin: origin)
            )
        );

    [Fact]
    public void FractionalOriginRoundsOutwards()
    {
        /// Spans 0.5..2.5, so it touches pixels 0, 1 and 2
        var sprite = Part(new(0, 0, 2, 2), new Vector2(0.5f, 0.25f));
        Assert.Equal(new Rectangle(0, 0, 3, 3), sprite.GetBounds());
        Assert.Equal(3, sprite.Width);
    }

    [Fact]
    public void NegativeFractionalOrigin()
    {
        /// Spans -0.5..1.5
        var sprite = Part(new(0, 0, 2, 2), Vector2.Zero, origin: new Vector2(0.5f, 0.5f));
        Assert.Equal(new Rectangle(-1, -1, 3, 3), sprite.GetBounds());
    }

    [Fact]
    public void SpriteUsesChildBounds()
    {
        /// Child bounds start at (10, 20)
        var child = Part(new(0, 0, 4, 4), new Vector2(10, 20));
        var sprite = new Sprite(child);
        Assert.Equal(new Rectangle(10, 20, 4, 4), sprite.GetBounds());
    }

    [Fact]
    public void RotationOnlyAffectsVisualBounds()
    {
        var sprite = Part(new(0, 0, 4, 2), Vector2.Zero).Rotate(MathF.PI / 2, Vector2.Zero);
        /// Layout ignores rotation, like a CSS transform
        Assert.Equal(new Rectangle(0, 0, 4, 2), sprite.GetBounds());
        /// (4 x 2) rotated a quarter turn around (0, 0) spans x -2..0, y 0..4
        Assert.Equal(new Rectangle(-2, 0, 2, 4), sprite.GetVisualBounds());
    }

    [Fact]
    public void RotatingAroundAPivotKeepsTheLayoutBoxInPlace()
    {
        /// Like a shaking sapling: 16 x 32, rotating around its bottom center
        var unrotated = Part(new(0, 0, 16, 32), Vector2.Zero);
        foreach (var angle in new[] { 0.1f, -0.25f, MathF.PI / 2 })
        {
            Assert.Equal(new Rectangle(0, 0, 16, 32), unrotated.Rotate(angle, new Vector2(8, 32)).GetBounds());
        }

        /// The visual bounds still match rotating every corner around the pivot:
        /// a quarter turn around (8, 32) spans x 8..40, y 24..40
        Assert.Equal(
            new Rectangle(8, 24, 32, 16),
            unrotated.Rotate(MathF.PI / 2, new Vector2(8, 32)).GetVisualBounds()
        );
    }

    [Fact]
    public void RotationsCompose()
    {
        var part = Part(new(0, 0, 16, 32), Vector2.Zero);
        var twice = part.Rotate(MathF.PI / 4, new Vector2(8, 32)).Rotate(MathF.PI / 4, new Vector2(8, 32));
        var once = part.Rotate(MathF.PI / 2, new Vector2(8, 32));
        Assert.Equal(once.GetVisualBounds(), twice.GetVisualBounds());
        Assert.Equal(once.GetBounds(), twice.GetBounds());

        /// Different pivots: a quarter turn around (0, 0) spans x -32..0, y 0..16;
        /// another quarter turn around (100, 0) then spans x 84..100, y -132..-100
        var a = part.Rotate(MathF.PI / 2, Vector2.Zero).Rotate(MathF.PI / 2, new Vector2(100, 0));
        Assert.Equal(new Rectangle(84, -132, 16, 32), a.GetVisualBounds());
    }

    [Fact]
    public void DeeplyNestedSpritesAreCheap()
    {
        ISprite sprite = Part(new(0, 0, 4, 4), Vector2.Zero);
        for (var i = 0; i < 64; i++)
            sprite = new Sprite([SpritePart.Create(sprite), SpritePart.Create(sprite, position: new(1, 1))]);

        Assert.Equal(new Rectangle(0, 0, 68, 68), sprite.GetBounds());
    }

    [Fact]
    public void EmptySprites()
    {
        Assert.Equal(Rectangle.Empty, new ClippableSprite(ImmutableArray<ClippableSpritePart>.Empty).GetBounds());
        Assert.Equal(Rectangle.Empty, new Sprite(ImmutableArray<SpritePart>.Empty).GetBounds());
    }

    [Fact]
    public void BoundsFollowWith()
    {
        var sprite = new Sprite(Part(new(0, 0, 4, 4), Vector2.Zero));
        var moved = sprite with { Parts = [SpritePart.Create(sprite.Parts[0].Drawable, position: new(5, 5))] };
        Assert.Equal(new Rectangle(5, 5, 4, 4), moved.GetBounds());
    }
}

public class ProjectToTests
{
    static readonly Texture2D Texture = FakeTexture.Create(64, 64);

    static ClippableSprite Square(int size, Vector2 position = default) =>
        new(
            ImmutableArray.Create(
                ClippableSpritePart.Create(Texture, sourceRect: new(0, 0, size, size), position: position)
            )
        );

    [Fact]
    public void ScalesByNonIntegerFactor()
    {
        var projected = Square(16).ProjectTo(new Rectangle(0, 0, 24, 24));
        Assert.Equal(new Vector2(1.5f, 1.5f), Assert.Single(projected.Parts).Scale);
        Assert.Equal(new Rectangle(0, 0, 24, 24), projected.GetBounds());
    }

    [Fact]
    public void RespectsBoundsLocation()
    {
        var projected = Square(16, new Vector2(10, 5)).ProjectTo(new Rectangle(100, 200, 32, 16));
        Assert.Equal(new Rectangle(100, 200, 32, 16), projected.GetBounds());
    }

    [Fact]
    public void SpriteRespectsBoundsLocation()
    {
        var projected = new Sprite(Square(16, new Vector2(-8, 4))).ProjectTo(new Rectangle(1, 2, 8, 8));
        Assert.Equal(new Rectangle(1, 2, 8, 8), projected.GetBounds());
    }

    [Fact]
    public void ViaTextureSprite()
    {
        var sprite = new TextureSprite(Texture, new Rectangle(0, 0, 16, 16));
        Assert.Equal(new Rectangle(0, 0, 24, 40), sprite.ProjectTo(new Rectangle(0, 0, 24, 40)).GetBounds());
    }

    [Fact]
    public void ZeroSizeDoesNotThrow()
    {
        var empty = new ClippableSprite(ImmutableArray<ClippableSpritePart>.Empty);
        Assert.Empty(empty.ProjectTo(new Rectangle(0, 0, 10, 10)).Parts);
        Assert.Equal(Rectangle.Empty, new Sprite(empty).ProjectTo(new Rectangle(0, 0, 10, 10)).GetBounds());
    }
}
