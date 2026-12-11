using Dral.Sprites;
using Microsoft.Xna.Framework;

namespace Dral.Sprites.Tests;

public class RectangleTests
{
    [Fact]
    public void FitInside_a_wide_box_centers_horizontally()
    {
        var box = new Rectangle(0, 0, 200, 100);
        Assert.Equal(new Rectangle(50, 0, 100, 100), box.FitInside(new Rectangle(0, 0, 16, 16)));
    }

    [Fact]
    public void FitInside_a_tall_box_centers_vertically()
    {
        var box = new Rectangle(10, 10, 100, 200);
        Assert.Equal(new Rectangle(10, 60, 100, 100), box.FitInside(new Rectangle(0, 0, 16, 16)));
    }

    [Fact]
    public void FitInside_keeps_the_aspect_ratio()
    {
        var fitted = new Rectangle(0, 0, 100, 100).FitInside(new Rectangle(0, 0, 16, 32));
        Assert.Equal(new Rectangle(25, 0, 50, 100), fitted);
    }

    [Fact]
    public void CenteredInside_centers_a_smaller_size()
    {
        var container = new Rectangle(0, 0, 100, 50);
        Assert.Equal(new Rectangle(30, 15, 40, 20), Rectangle.CenteredInside(container, 40, 20));
        Assert.Equal(container, Rectangle.CenteredInside(container));
    }

    [Fact]
    public void NonZeroOrNull_is_null_for_the_empty_rectangle()
    {
        Assert.Null(Rectangle.Empty.NonZeroOrNull());
        Assert.Equal(new Rectangle(1, 2, 3, 4), new Rectangle(1, 2, 3, 4).NonZeroOrNull());
    }
}
