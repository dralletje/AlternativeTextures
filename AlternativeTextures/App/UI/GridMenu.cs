using System;
using System.Collections.Generic;
using System.Linq;
using Dral.Optics;
using DralGeometry;
using Incubator;
using Incubator.MonoGame;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;

namespace AlternativeTextures.App.UI;

internal class GridMenu(
    ICollection<GridMenu.Item> items,
    GridSize gridSize,
    string uiTitle = "Paint Bucket",
    Action<GridMenu.Item>? onPress = null
) : LayoutMenu
{
    internal interface Item : IDraw
    {
        public string? DisplayName { get; }
        public string? HoverText { get; }
    }

    readonly State<FocusElement?> Focus = new(new FocusElement.InGrid((0, 0)));

    /// Read-only view on the focus, for tests
    internal FocusElement? CurrentFocus => Focus.Value;
    readonly State<bool> IsScrolling = new(false);
    readonly State<Item?> hovered = new(null);

    ShopMenu.ShopCachedTheme VisualTheme = new(null);

    /// Frame of the scrollbar from the last render, used to map the mouse to a scroll position while dragging the thumb
    Rectangle? scrollbarFrame = null;

    bool HasScrollbar => items.Count > gridSize.Count;
    int VirtualRows => (int)Math.Ceiling((double)items.Count / gridSize.Columns);
    int MaxScroll => Math.Max(0, VirtualRows - gridSize.Rows);

    public IState<int> rowsScrolled => field ??= new MappedState<int, int>(
        new State<int>(0),
        v => Math.Clamp(v, 0, this.MaxScroll),
        v => Math.Clamp(v, 0, this.MaxScroll)
    );

    public override void receiveScrollWheelAction(int direction)
    {
        base.receiveScrollWheelAction(direction);
        if (direction > 0)
        {
            rowsScrolled.Value--;
        }
        else if (direction < 0)
        {
            rowsScrolled.Value++;
        }
    }

    public override void leftClickHeld(int x, int y)
    {
        base.leftClickHeld(x, y);
        if (IsScrolling.Value && scrollbarFrame is { } frame)
        {
            var progress = VerticalScrollbar.ProgressAt(frame, y);
            rowsScrolled.Value = (int)Math.Round(progress * MaxScroll);
        }
    }

    public override void releaseLeftClick(int x, int y)
    {
        base.releaseLeftClick(x, y);
        IsScrolling.Value = false;
    }

    public override void Render(ref DrawableBuilder UI)
    {
        var menuWidth = 832;
        var menuHeight = 576;
        if (
            LocalizedContentManager.CurrentLanguageCode
            is LocalizedContentManager.LanguageCode.ko
                or LocalizedContentManager.LanguageCode.fr
        )
        {
            menuHeight += 64;
        }

        UI += Game1.fadeToBlackRect.MultiplyColor(Color.Black * 0.75f);
        using (UI.Group(Rectangle.CenteredInside(UI.Frame, width: menuWidth, height: menuHeight)))
        {
            UI += new StringWithScrollCenteredAt(uiTitle).At(UI.Frame.Width / 2, -64);

            UI += new TextureBox(MouseCursorOrSomethingSprite);

            var menuPadding = new Padding(all: 16) { Top = 20, Right = 12 } + new Padding(all: 16);
            using (UI.Group(UI.Frame - menuPadding))
            {
                var currentPageItems = items.Skip(rowsScrolled.Value * gridSize.Columns).Take(gridSize.Count);
                foreach (var (coord, item) in GridLayout.Create(UI, gridSize, currentPageItems))
                {
                    UI += new TextureBox()
                    {
                        Texture = VisualTheme.ItemRowBackgroundSprite,
                        Color =
                            (ReferenceEquals(this.hovered.Value, item) && !IsScrolling)
                                ? VisualTheme.ItemRowBackgroundHoverColor
                                : Color.White,
                        DrawShadow = false,
                    };

                    UI += item.Padding(new Padding(all: 12));

                    if (onPress is { } onPressYeah)
                    {
                        UI += new OnEventsLayout()
                        {
                            OnLeftClick = () =>
                            {
                                onPressYeah(item);
                                this.exitThisMenu();
                                return true;
                            },
                        };
                    }

                    UI += new FocusHandlerLayout<FocusElement?>(Focus, new FocusElement.InGrid(coord))
                    {
                        OnUnhandledMove = (direction) => snapBehavior(direction, coord),
                    };

                    var currentFrame = UI.Frame;
                    UI.OnHover += (point) =>
                    {
                        if (currentFrame.Contains(point))
                        {
                            hovered.Value = item;
                            return true;
                        }
                        return false;
                    };
                }
            }

            scrollbarFrame = null;
            if (HasScrollbar)
            {
                var scrollProgress = MaxScroll == 0 ? 0 : Math.Clamp((float)rowsScrolled.Value / MaxScroll, 0, 1);
                var frame =
                    new Rectangle(
                        x: UI.Frame.X + UI.Frame.Width + 16,
                        y: UI.Frame.Y,
                        width: 48,
                        height: UI.Frame.Height
                    ) - new Padding(vertical: 16);
                scrollbarFrame = frame;

                UI += new VerticalScrollbar(Progress: scrollProgress)
                {
                    Focus = FocusElement.InScrollbar.Prism.ZoomStruct(Focus),
                    OnUpClick = this.upArrowPressed,
                    OnDownClick = this.downArrowPressed,
                    OnThumbClick = () =>
                    {
                        this.IsScrolling.Value = true;
                    },
                    OnUnhandledMove = (from, direction) =>
                    {
                        if (direction is Direction.Left)
                        {
                            var startindex = from switch
                            {
                                VerticalScrollbar.FocusElement.UpArrow => gridSize.Columns - 1,
                                VerticalScrollbar.FocusElement.Thumb => ((gridSize.Rows / 2) * gridSize.Columns)
                                    + (gridSize.Columns - 1),
                                VerticalScrollbar.FocusElement.DownArrow => gridSize.Count - 1,
                            };

                            var itemsInCurrentView = items.Count - (rowsScrolled.Value * gridSize.Columns);
                            startindex = Math.Clamp(startindex, 0, itemsInCurrentView - 1);
                            var coord = gridSize.PositionForIndex(startindex);
                            Focus.Value = new FocusElement.InGrid(coord);
                        }
                    },
                }.Frame(frame);
            }

            if (hovered.Value?.DisplayName is { } displayName)
            {
                UI += new StringWithScrollCenteredAt(displayName, "").At(x: UI.Frame.Width / 2, y: UI.Frame.Height);
            }
        }

        if (this.hovered.Value?.HoverText is { } hoverText)
        {
            UI += new HoverText(hoverText);
        }

        UI += new Mouse();
    }

    protected override void ClearHover()
    {
        this.hovered.Value = null;
    }

    public void ScrollTo(int index)
    {
        if (index < 0 || index >= items.Count)
        {
            return;
        }

        /// The row we want to see, but no further than the last scrollable row
        var row = Math.Clamp(index / gridSize.Columns, 0, MaxScroll);
        rowsScrolled.Value = row;

        if (Game1.options.SnappyMenus)
        {
            var indexRelativeToRow = index - (row * gridSize.Columns);
            Focus.Value = new FocusElement.InGrid(gridSize.PositionForIndex(indexRelativeToRow));
        }
    }

    void snapBehavior(Direction direction, (int column, int row) coords)
    {
        var (column, row) = coords;
        var index = (row * gridSize.Columns) + column;

        var isFirstRow = row == 0;
        var isLastRow = row + 1 == gridSize.Rows;

        var isLastColumn = column + 1 == gridSize.Columns;

        var canScrollMore = rowsScrolled.Value + gridSize.Rows < VirtualRows;
        var itemsScrolled = rowsScrolled.Value * gridSize.Columns;

        switch (direction)
        {
            case Direction.Down:
                {
                    if (isLastRow && canScrollMore)
                    {
                        rowsScrolled.Value++;
                        /// The last row might not be full, so don't leave focus on an empty cell
                        var newItemsScrolled = rowsScrolled.Value * gridSize.Columns;
                        if (newItemsScrolled + index >= items.Count)
                        {
                            Focus.Value = new FocusElement.InGrid(
                                gridSize.PositionForIndex(items.Count - 1 - newItemsScrolled)
                            );
                        }
                    }
                    else if (!isLastRow && itemsScrolled + index + gridSize.Columns < items.Count)
                    {
                        if (Game1.options.SnappyMenus)
                        {
                            Focus.Value = new FocusElement.InGrid((column, row + 1));
                        }
                    }
                    break;
                }
            case Direction.Up:
                {
                    if (isFirstRow && rowsScrolled.Value > 0)
                    {
                        rowsScrolled.Value--;
                    }
                    else if (!isFirstRow)
                    {
                        if (Game1.options.SnappyMenus)
                        {
                            Focus.Value = new FocusElement.InGrid((column, row - 1));
                        }
                    }
                    break;
                }
            case Direction.Left:
                {
                    if (column > 0)
                    {
                        Focus.Value = new FocusElement.InGrid((column - 1, row));
                    }
                    break;
                }
            case Direction.Right:
                {
                    if (!isLastColumn && itemsScrolled + index + 1 < items.Count)
                    {
                        Focus.Value = new FocusElement.InGrid((column + 1, row));
                    }
                    else if (!HasScrollbar)
                    {
                        /// Nothing to the right
                    }
                    else if ((row + 1) / (float)gridSize.Rows > 0.5)
                    {
                        Focus.Value = new FocusElement.InScrollbar(VerticalScrollbar.FocusElement.DownArrow);
                    }
                    else
                    {
                        Focus.Value = new FocusElement.InScrollbar(VerticalScrollbar.FocusElement.UpArrow);
                    }
                    break;
                }
        }
    }

    private void downArrowPressed()
    {
        rowsScrolled.Value++;
    }

    private void upArrowPressed()
    {
        rowsScrolled.Value--;
    }

    public closed record FocusElement
    {
        [Dral.Optics.Generate.Prism]
        public record InScrollbar(VerticalScrollbar.FocusElement focusElement) : FocusElement { }

        public record InGrid((int column, int row) Element) : FocusElement;
    }

    /// TODO Go over the code and collect these `Game!.mouseCursors` sprites
    /// .... because I don't know what they are, but they aint mouseCursors
    TextureSprite MouseCursorOrSomethingSprite = Game1.mouseCursors.Clip(new Rectangle(384, 373, 18, 18));
}

static class IPrismExtensions
{
    class PrismStateStruct<Outer, Inner>(IState<Outer?> state, IPrism<Outer, Inner> prism) : IState<Inner?>
        where Inner : struct
    {
        public Inner? Value
        {
            /// Careful: in a switch with an `x` arm, `default` would be `default(Inner)` (the first enum
            /// value), not null, and the element with that value would think it's focused.
            get => state.Value is { } notnull && prism.TryDowncast(notnull, out var x) ? x : (Inner?)null;
            set => state.Value = value is { } notnull ? prism.Upcast(notnull) : default;
        }

        public IState<Inner?> asState() => this;
    }

    extension<From, To>(IPrism<From, To> prism)
        where To : struct
    {
        public IState<To?> ZoomStruct(IState<From?> outerState)
        {
            return new PrismStateStruct<From, To>(outerState, prism);
        }
    }
}
