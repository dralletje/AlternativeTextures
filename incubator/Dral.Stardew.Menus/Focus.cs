using System;
using System.Collections.Generic;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;

namespace Dral.Stardew.Menus;

static class MouseHelper
{
    public static void SnapToBounds(Rectangle bounds)
    {
        Game1.setMousePosition(bounds.Right - (bounds.Width / 4), bounds.Bottom - (bounds.Height / 4), ui_scale: true);
    }
}

public record OnEventsLayout() : ILayout
{
    /// False when it's for what is below this
    public Func<bool>? OnLeftClick { get; init; } = null;

    public void Render(ref DrawableBuilder UI)
    {
        var currentFrame = UI.Frame;
        if (OnLeftClick is { } onLeftClick)
        {
            UI.OnLeftClick += (point) => currentFrame.Contains(point) && onLeftClick();
        }
    }
}

/// What the cursor last jumped to. There's one cursor, so all of a menu shares this.
public sealed class FocusSnapMemory
{
    public object? LastSnapped;
}

/// Makes this a place that a controller or keyboard can go to.
/// `T` needs a value for nothing: use `MyEnum?` for an enum, or its default would be a real neighbour.
public record FocusHandlerLayout<T>(IState<T>? FocusState, T Me) : ILayout
{
    public T? UpNeighbour;
    public T? LeftNeighbour;
    public T? DownNeighbour;
    public T? RightNeighbour;

    public Action<Direction>? OnUnhandledMove;

    static readonly EqualityComparer<T> Comparer = EqualityComparer<T>.Default;

    public void Render(ref DrawableBuilder UI)
    {
        var currentFrame = UI.Frame;
        var focusAtRender = FocusState is null ? default : FocusState.Value;
        var memory = UI.Memory.Get<FocusSnapMemory>();
        var me = Me;

        /// So this renders again when it changes
        _ = LayoutMenu.SnappyMenus.Value;

        UI.OnUpdate += (isFirst) =>
        {
            if (!Game1.options.SnappyMenus)
            {
                /// Jump again when it's turned on
                memory.LastSnapped = null;
                return;
            }
            if (focusAtRender is null || !Comparer.Equals(focusAtRender, me))
                return;

            if (isFirst || !Equals(memory.LastSnapped, me))
            {
                MouseHelper.SnapToBounds(currentFrame);
                memory.LastSnapped = me;
            }
        };

        UI.OnMovementKey += (Direction direction) =>
        {
            if (focusAtRender is not null && Comparer.Equals(focusAtRender, Me))
            {
                var maybeNextFocus = direction switch
                {
                    Direction.Up => UpNeighbour,
                    Direction.Right => RightNeighbour,
                    Direction.Down => DownNeighbour,
                    Direction.Left => LeftNeighbour,
                };
                if (maybeNextFocus is { } nextFocus)
                {
                    FocusState?.Value = nextFocus;
                }
                else
                {
                    OnUnhandledMove?.Invoke(direction);
                }
            }
        };
    }
}
