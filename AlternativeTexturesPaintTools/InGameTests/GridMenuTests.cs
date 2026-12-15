#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.UI;
using DralGeometry;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using AlternativeTextures.InGameTests;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTexturesPaintTools.InGameTests;

/// Drives a real GridMenu through the same methods the game calls for input.
static class GridMenuTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("GridMenu: gamepad navigation through the grid, scrolling and the scrollbar", GamepadNavigation),
            new("GridMenu: scroll wheel, ScrollTo and clamping", ScrollWheelAndScrollTo),
            new("GridMenu: with few items there's no scrollbar to fall into", FewItems),
            new("GridMenu: closing or replacing the menu releases its subscriptions", ReleasesSubscriptions),
            new("GridMenu: lays out in UI coordinates at 150% UI scale", UiScale),
        ];

    sealed record TestItem(int Index) : GridMenu.Item
    {
        public string? DisplayName => $"Item {Index}";
        public string? HoverText => null;

        public void Draw(SpriteBatch spriteBatch, Rectangle destination) { }
    }

    static readonly GridSize Size = new(rows: 3, columns: 5);
    const int Up = 0,
        Right = 1,
        Down = 2,
        Left = 3;

    static GridMenu Open(TestContext ctx, int itemCount)
    {
        var menu = new GridMenu([.. Enumerable.Range(0, itemCount).Select(i => (GridMenu.Item)new TestItem(i))], Size, uiTitle: "In-game test");
        Game1.activeClickableMenu = menu;
        ctx.Defer(() =>
        {
            if (Game1.activeClickableMenu == menu)
                Game1.exitActiveMenu();
        });
        return menu;
    }

    static void UseGamepad(TestContext ctx)
    {
        SetOption(ctx, () => Game1.options.gamepadControls, v => Game1.options.gamepadControls = v, true);
        SetOption(ctx, () => Game1.options.snappyMenus, v => Game1.options.snappyMenus = v, true);
    }

    static GridMenu.FocusElement Cell(int column, int row) => new GridMenu.FocusElement.InGrid((column, row));

    static GridMenu.FocusElement Scrollbar(VerticalScrollbar.FocusElement element) => new GridMenu.FocusElement.InScrollbar(element);

    /// Press a direction like the game does, then let the menu re-render and run its update handlers
    static IEnumerable<Wait> Press(GridMenu menu, int direction, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            menu.applyMovementKey(direction);
            yield return Wait.Ticks(2);
        }
    }

    static Point Mouse => Game1.getMousePosition(ui_scale: true);

    static IEnumerable<Wait> GamepadNavigation(TestContext ctx)
    {
        UseGamepad(ctx);
        var menu = Open(ctx, itemCount: 40);
        yield return Wait.Ticks(3);

        ctx.Equal(Cell(0, 0), menu.CurrentFocus, "Initial focus");
        var mouseAtStart = Mouse;
        ctx.True(menu.isWithinBounds(mouseAtStart.X, mouseAtStart.Y), $"Mouse snapped into the menu (at {mouseAtStart})");
        /// The grid is centred and the scrollbar is on its right, so the first item is left of the centre
        ctx.True(mouseAtStart.X < menu.xPositionOnScreen + (menu.width / 2), $"Mouse snapped to the first item, not the scrollbar (at {mouseAtStart})");

        foreach (var wait in Press(menu, Down, 2)) yield return wait;
        ctx.Equal(Cell(0, 2), menu.CurrentFocus, "Focus after Down x2");
        ctx.Equal(0, menu.rowsScrolled.Value, "Rows scrolled after Down x2");

        foreach (var wait in Press(menu, Down)) yield return wait;
        ctx.Equal(Cell(0, 2), menu.CurrentFocus, "Focus stays on the last row while scrolling");
        ctx.Equal(1, menu.rowsScrolled.Value, "Rows scrolled after moving past the last row");

        foreach (var wait in Press(menu, Right, 4)) yield return wait;
        ctx.Equal(Cell(4, 2), menu.CurrentFocus, "Focus after Right x4");
        ctx.True(Mouse.X > mouseAtStart.X, $"Mouse followed the focus to the right ({mouseAtStart} → {Mouse})");

        foreach (var wait in Press(menu, Right)) yield return wait;
        ctx.Equal(Scrollbar(VerticalScrollbar.FocusElement.DownArrow), menu.CurrentFocus, "Right from the bottom row goes to the down arrow");

        foreach (var wait in Press(menu, Up)) yield return wait;
        ctx.Equal(Scrollbar(VerticalScrollbar.FocusElement.Thumb), menu.CurrentFocus, "Up from the down arrow");

        foreach (var wait in Press(menu, Left)) yield return wait;
        ctx.True(menu.CurrentFocus is GridMenu.FocusElement.InGrid, $"Left from the thumb goes back into the grid (got {menu.CurrentFocus})");

        foreach (var wait in Press(menu, Up, 5)) yield return wait;
        ctx.Equal(0, menu.rowsScrolled.Value, "Up past the first row scrolls back to the top");
    }

    static IEnumerable<Wait> ScrollWheelAndScrollTo(TestContext ctx)
    {
        UseGamepad(ctx);
        var menu = Open(ctx, itemCount: 40);
        yield return Wait.Ticks(3);
        var maxScroll = (int)Math.Ceiling(40.0 / Size.Columns) - Size.Rows;

        menu.receiveScrollWheelAction(-120);
        ctx.Equal(1, menu.rowsScrolled.Value, "Scrolling down once");
        menu.receiveScrollWheelAction(120);
        menu.receiveScrollWheelAction(120);
        ctx.Equal(0, menu.rowsScrolled.Value, "Scrolling up past the top clamps");
        for (var i = 0; i < 20; i++)
            menu.receiveScrollWheelAction(-120);
        ctx.Equal(maxScroll, menu.rowsScrolled.Value, "Scrolling down past the bottom clamps");
        yield return Wait.Ticks(2);

        menu.ScrollTo(0);
        menu.ScrollTo(37);
        yield return Wait.Ticks(3);
        ctx.Equal(maxScroll, menu.rowsScrolled.Value, "ScrollTo(37) scrolls to the end");
        var expectedIndexInView = 37 - (maxScroll * Size.Columns);
        ctx.Equal(Cell(expectedIndexInView % Size.Columns, expectedIndexInView / Size.Columns), menu.CurrentFocus, "ScrollTo(37) focuses item 37");

        ctx.NoThrow(() => menu.ScrollTo(-1), "ScrollTo(-1)");
        ctx.NoThrow(() => menu.ScrollTo(1000), "ScrollTo(1000)");
        yield return Wait.Ticks(2);
    }

    static IEnumerable<Wait> FewItems(TestContext ctx)
    {
        UseGamepad(ctx);
        var menu = Open(ctx, itemCount: 4);
        yield return Wait.Ticks(3);

        foreach (var wait in Press(menu, Right, 3)) yield return wait;
        ctx.Equal(Cell(3, 0), menu.CurrentFocus, "Focus on the last item");

        foreach (var wait in Press(menu, Right)) yield return wait;
        ctx.Equal(Cell(3, 0), menu.CurrentFocus, "Right from the last item stays (there's no scrollbar)");

        foreach (var wait in Press(menu, Down)) yield return wait;
        ctx.Equal(Cell(3, 0), menu.CurrentFocus, "Down with nothing below stays");
    }

    static IEnumerable<Wait> ReleasesSubscriptions(TestContext ctx)
    {
        var before = Game2.SnappyMenus.SubscriberCount;

        var menu = Open(ctx, itemCount: 10);
        yield return Wait.Ticks(3);
        ctx.True(Game2.SnappyMenus.SubscriberCount > before, "The open menu's render depends on SnappyMenus (otherwise this test proves nothing)");

        menu.exitThisMenu(playSound: false);
        yield return Wait.Ticks(3);
        ctx.Equal(before, Game2.SnappyMenus.SubscriberCount, "Subscribers after exitThisMenu");

        Open(ctx, itemCount: 10);
        yield return Wait.Ticks(3);
        Game1.activeClickableMenu = null;
        yield return Wait.Ticks(3);
        ctx.Equal(before, Game2.SnappyMenus.SubscriberCount, "Subscribers after replacing activeClickableMenu directly");
    }

    static IEnumerable<Wait> UiScale(TestContext ctx)
    {
        SetOption(ctx, () => Game1.options.desiredUIScale, v => Game1.options.desiredUIScale = v, 1.5f);
        /// Game1.Update copies desiredUIScale into baseUIScale and refreshes the UI viewport
        yield return Wait.Until(() => Math.Abs(Game1.options.baseUIScale - 1.5f) < 0.01f, "UI scale to reach 150%");
        yield return Wait.Ticks(2);

        UseGamepad(ctx);
        var menu = Open(ctx, itemCount: 40);
        yield return Wait.Ticks(5);

        ctx.Equal((Game1.uiViewport.Width, Game1.uiViewport.Height), (menu.width, menu.height), "Menu size vs. UI viewport");
        var mouse = Mouse;
        ctx.True(
            mouse.X >= 0 && mouse.Y >= 0 && mouse.X < Game1.uiViewport.Width && mouse.Y < Game1.uiViewport.Height,
            $"Snapped mouse {mouse} is inside the UI viewport {Game1.uiViewport}"
        );

        foreach (var wait in Press(menu, Down)) yield return wait;
        ctx.Equal(Cell(0, 1), menu.CurrentFocus, "Navigation still works at 150%");
    }
}
#endif
