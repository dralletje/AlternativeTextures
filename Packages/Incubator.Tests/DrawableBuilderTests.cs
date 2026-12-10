using AlternativeTextures.App.UI;
using Dral.Sprites;
using Incubator.MonoGame;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Incubator.Tests;

public class DrawableBuilderTests
{
    sealed record Box(string Name) : IDraw
    {
        public void Draw(SpriteBatch spriteBatch, Rectangle destination) { }
    }

    static readonly Rectangle Root = new(0, 0, 800, 600);

    [Fact]
    public void CollectsDrawablesInOrder()
    {
        var UI = new DrawableBuilder(Root);
        UI += new Box("a");
        UI += new Box("b");
        var result = UI.Finish();

        Assert.Equal([new Box("a"), new Box("b")], result.Drawables);
    }

    [Fact]
    public void GroupsBecomeOneDrawableAtTheirFrame()
    {
        var inner = new Rectangle(10, 20, 30, 40);
        var UI = new DrawableBuilder(Root);
        UI += new Box("before");
        using (UI.Group(inner))
        {
            Assert.Equal(inner, UI.Frame);
            UI += new Box("inside 1");
            UI += new Box("inside 2");
        }
        Assert.Equal(Root, UI.Frame);
        UI += new Box("after");
        var result = UI.Finish();

        Assert.Equal(3, result.Drawables.Count);
        var group = Assert.IsType<AbsoluteFramedDrawable>(result.Drawables[1]);
        Assert.Equal(inner, group.Frame);
        Assert.Equal([new Box("inside 1"), new Box("inside 2")], Assert.IsType<DrawableGroup>(group.Drawable).Drawables);
    }

    [Fact]
    public void NestedGroupsRestoreTheirParentsFrame()
    {
        var outer = new Rectangle(100, 100, 200, 200);
        var inner = new Rectangle(110, 110, 50, 50);
        var UI = new DrawableBuilder(Root);
        using (UI.Group(outer))
        {
            using (UI.Group(inner))
            {
                Assert.Equal(inner, UI.Frame);
            }
            Assert.Equal(outer, UI.Frame);
        }
        Assert.Equal(Root, UI.Frame);
        Assert.Single(UI.Finish().Drawables);
    }

    [Fact]
    public void ClosingGroupsOutOfOrderThrows()
    {
        var UI = new DrawableBuilder(Root);
        var first = UI.Group(new Rectangle(0, 0, 10, 10));
        var second = UI.Group(new Rectangle(0, 0, 5, 5));
        try
        {
            first.Dispose();
            Assert.Fail("Closing the outer group first should throw");
        }
        catch (InvalidOperationException) { }
        second.Dispose();
    }

    [Fact]
    public void FinishingWithAnOpenGroupThrows()
    {
        var UI = new DrawableBuilder(Root);
        _ = UI.Group(new Rectangle(0, 0, 10, 10));
        try
        {
            UI.Finish();
            Assert.Fail("Finish with an open group should throw");
        }
        catch (InvalidOperationException) { }
    }

    [Fact]
    public void FinishingTwiceThrows()
    {
        var UI = new DrawableBuilder(Root);
        UI.Finish();
        try
        {
            UI.Finish();
            Assert.Fail("A second Finish should throw");
        }
        catch (InvalidOperationException) { }
    }

    [Fact]
    public void CollectsHandlersInRegistrationOrder()
    {
        var log = new List<string>();
        var UI = new DrawableBuilder(Root);
        UI.OnLeftClick += _ => { log.Add("click 1"); return false; };
        UI.OnLeftClick += _ => { log.Add("click 2"); return true; };
        UI.OnMovementKey += direction => log.Add($"move {direction}");
        UI.OnUpdate += isFirst => log.Add($"update {isFirst}");
        UI.OnHover += _ => { log.Add("hover"); return true; };
        var result = UI.Finish();

        foreach (var handler in result.LeftClickHandlers)
            handler(Point.Zero);
        result.MovementKeyHandlers.Single()(Direction.FromNumber(2));
        result.UpdateHandlers.Single()(true);
        result.HoverHandlers.Single()(Point.Zero);

        Assert.Equal(["click 1", "click 2", "move Down", "update True", "hover"], log);
    }

    sealed record RecordingLayout(List<Rectangle> SeenFrames) : ILayout
    {
        public void Render(ref DrawableBuilder UI)
        {
            SeenFrames.Add(UI.Frame);
            UI += new Box("from layout");
            UI.OnUpdate += _ => { };
        }
    }

    [Fact]
    public void LayoutsRenderIntoTheSameBuilder()
    {
        var frames = new List<Rectangle>();
        var UI = new DrawableBuilder(Root);
        UI += new RecordingLayout(frames);
        var result = UI.Finish();

        Assert.Equal([Root], frames);
        Assert.Equal([new Box("from layout")], result.Drawables);
        Assert.Single(result.UpdateHandlers);
    }

    [Fact]
    public void FramedLayoutsRenderInsideTheirFrame()
    {
        var frame = new Rectangle(5, 6, 7, 8);
        var frames = new List<Rectangle>();
        var UI = new DrawableBuilder(Root);
        UI += new RecordingLayout(frames).Frame(frame);
        var result = UI.Finish();

        Assert.Equal([frame], frames);
        Assert.Equal(frame, Assert.IsType<AbsoluteFramedDrawable>(Assert.Single(result.Drawables)).Frame);
    }

    sealed class Counter
    {
        public int Renders;
    }

    [Fact]
    public void MemorySurvivesRendersOnlyWhenPassedIn()
    {
        var memory = new RenderMemory();
        for (var i = 0; i < 3; i++)
        {
            var UI = new DrawableBuilder(Root, memory: memory);
            UI.Memory.Get<Counter>().Renders++;
            UI.Finish();
        }
        Assert.Equal(3, memory.Get<Counter>().Renders);

        var fresh = new DrawableBuilder(Root);
        Assert.Equal(0, fresh.Memory.Get<Counter>().Renders);
    }

    [Theory]
    [InlineData(0, Direction.Up)]
    [InlineData(1, Direction.Right)]
    [InlineData(2, Direction.Down)]
    [InlineData(3, Direction.Left)]
    public void DirectionsMatchTheGamesNumbering(int number, Direction direction)
    {
        Assert.Equal(direction, Direction.FromNumber(number));
    }
}
