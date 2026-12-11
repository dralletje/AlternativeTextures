using System;
using System.Collections.Generic;
using AlternativeTextures;
using AlternativeTextures.App.UI;
using Incubator;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using Incubator.MonoGame;

static class MouseHelper
{
    public static void SnapToBounds(Rectangle bounds)
    {
        Game1.setMousePosition(bounds.Right - (bounds.Width / 4), bounds.Bottom - (bounds.Height / 4), ui_scale: true);
    }
}

public static class Component_Id
{
    extension(ILayout layout)
    {
        /// <typeparam name="T">
        /// The focus type including its "nothing focused" value, see <see cref="FocusHandlerLayout{T}"/>.
        /// </typeparam>
        public ILayout Focus<T>(IState<T>? focusState, T me, MoveHandlers<T> moveHandlers) =>
            new CombineLayout(
                layout,
                new FocusHandlerLayout<T>(FocusState: focusState, Me: me)
                {
                    UpNeighbour = moveHandlers.UpNeighbour,
                    LeftNeighbour = moveHandlers.LeftNeighbour,
                    DownNeighbour = moveHandlers.DownNeighbour,
                    RightNeighbour = moveHandlers.RightNeighbour,

                    OnUnhandledMove = moveHandlers.OnUnhandledMove,
                }
            );

        public ILayout On(Func<bool>? onLeftClick) =>
            new CombineLayout(layout, new OnEventsLayout() { OnLeftClick = onLeftClick });
    }
}

public record OnEventsLayout() : ILayout
{
    /// Returns whether the click was handled. When `false`, the click falls through to elements below.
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

public record MoveHandlers<T>()
{
    public T? UpNeighbour;
    public T? LeftNeighbour;
    public T? DownNeighbour;
    public T? RightNeighbour;

    public Action<Direction>? OnUnhandledMove;
}

public record CombineLayout(ILayout a, ILayout b) : ILayout
{
    public void Render(ref DrawableBuilder UI)
    {
        UI += a;
        UI += b;
    }
}

/// What the (single) mouse cursor was last snapped to, kept in the menu's <see cref="RenderMemory"/>
/// so it survives re-renders. Shared by all focus handlers in a menu, as there is only one cursor.
public sealed class FocusSnapMemory
{
    public object? LastSnapped;
}

/// Gamepad/keyboard focus for the current frame.
///
/// <typeparamref name="T"/> must be a type that has a "nothing" value, so a nullable struct
/// (e.g. `FocusHandlerLayout&lt;MyEnum?&gt;`) or a (nullable) reference type.
/// For a non-nullable struct, `default` would count as a real neighbour.
/// This is why there is one implementation for both structs and classes: we never write `T?` for
/// a `T` that is constrained to struct, so `IState&lt;T&gt;` is `IState&lt;MyEnum?&gt;` for structs and
/// `IState&lt;MyRecord?&gt;` for classes.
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

        // Read so that toggling SnappyMenus re-renders (and thus re-runs the update handler below)
        _ = Game2.SnappyMenus.Value;

        /// Runs after the render that created it, so `currentFrame` is up to date.
        /// Snaps when this element just got focus (compared to what we last snapped to),
        /// on the first render, or when SnappyMenus got turned (back) on.
        UI.OnUpdate += (isFirst) =>
        {
            if (!Game1.options.SnappyMenus)
            {
                /// Forget, so we snap again when SnappyMenus gets turned on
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
