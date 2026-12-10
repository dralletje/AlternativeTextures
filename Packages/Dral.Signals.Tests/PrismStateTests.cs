using Dral.Optics;
using Dral.Signals;

namespace Dral.Signals.Tests;

/// Same shape as GridMenu.FocusElement: a union where one variant wraps an enum
public abstract record Focus
{
    public enum Part
    {
        /// The first value: what `default(Part)` is
        Thumb,
        UpArrow,
        DownArrow,
    }

    [Dral.Optics.Generate.Prism]
    public record InScrollbar(Part Element) : Focus;

    public record InGrid(int Column, int Row) : Focus;
}

public class PrismStateTests
{
    [Fact]
    public void ReadsNullWhenTheUnionHoldsAnotherVariant()
    {
        /// Regression: this used to read as `Thumb`, so the scrollbar thumb thought it had focus
        var focus = new State<Focus?>(new Focus.InGrid(0, 0));
        var scrollbar = Focus.InScrollbar.Prism.ZoomStruct(focus);
        Assert.Null(scrollbar.Value);
    }

    [Fact]
    public void ReadsNullWhenTheUnionIsEmpty()
    {
        var focus = new State<Focus?>(null);
        Assert.Null(Focus.InScrollbar.Prism.ZoomStruct(focus).Value);
    }

    [Theory]
    [InlineData(Focus.Part.Thumb)]
    [InlineData(Focus.Part.UpArrow)]
    [InlineData(Focus.Part.DownArrow)]
    public void ReadsTheVariantsValue(Focus.Part part)
    {
        var focus = new State<Focus?>(new Focus.InScrollbar(part));
        Assert.Equal(part, Focus.InScrollbar.Prism.ZoomStruct(focus).Value);
    }

    [Fact]
    public void WritingAValueStoresTheVariant()
    {
        var focus = new State<Focus?>(new Focus.InGrid(1, 2));
        var scrollbar = Focus.InScrollbar.Prism.ZoomStruct(focus);

        scrollbar.Value = Focus.Part.DownArrow;
        Assert.Equal(new Focus.InScrollbar(Focus.Part.DownArrow), focus.Value);
    }

    [Fact]
    public void WritingNullClearsTheUnion()
    {
        var focus = new State<Focus?>(new Focus.InScrollbar(Focus.Part.UpArrow));
        Focus.InScrollbar.Prism.ZoomStruct(focus).Value = null;
        Assert.Null(focus.Value);
    }

    [Fact]
    public void WatchersTrackThroughThePrism()
    {
        var focus = new State<Focus?>(new Focus.InGrid(0, 0));
        var scrollbar = Focus.InScrollbar.Prism.ZoomStruct(focus);
        using var watcher = new Watcher<Focus.Part?>(() => scrollbar.Value);

        focus.Value = new Focus.InGrid(1, 0);
        Assert.True(watcher.HasChanges);
        Assert.Null(watcher.Run());

        focus.Value = new Focus.InScrollbar(Focus.Part.Thumb);
        Assert.Equal(Focus.Part.Thumb, watcher.Run());
    }

    [Fact]
    public void GeneratedPrismRoundTrips()
    {
        IPrism<Focus, Focus.Part> prism = Focus.InScrollbar.Prism;
        Assert.True(prism.TryDowncast(prism.Upcast(Focus.Part.UpArrow), out var part));
        Assert.Equal(Focus.Part.UpArrow, part);
        Assert.False(prism.TryDowncast(new Focus.InGrid(0, 0), out _));
    }
}
