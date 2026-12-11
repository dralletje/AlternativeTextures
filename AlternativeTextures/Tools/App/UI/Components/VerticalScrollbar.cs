using System;
using Dral.Sprites;
using Incubator;
using Incubator.MonoGame;
using Microsoft.Xna.Framework;
using StardewValley.Menus;

namespace AlternativeTextures.App.UI;

internal record VerticalScrollbar(float Progress) : ILayout
{
    public ShopMenu.ShopCachedTheme VisualTheme { get; init; } = new(null);

    public Action? OnUpClick = null;
    public Action? OnDownClick = null;
    public Action? OnThumbClick = null;
    public Action<FocusElement, Direction>? OnUnhandledMove = null;
    public IState<FocusElement?>? Focus = null;

    public enum FocusElement
    {
        Thumb,
        UpArrow,
        DownArrow,
    }

    const int ArrowWidth = 44;
    const int ArrowHeight = 48;
    const int TrackWidth = 24;
    const int ThumbHeight = 40;

    /// The frame of the track the thumb moves in, given the frame the scrollbar is rendered in.
    static Rectangle TrackFrame(Rectangle frame)
    {
        var centered = Geometry.Centered(frame, ArrowWidth);
        return Geometry.Centered(centered - new Padding(top: ArrowHeight + 12, bottom: ArrowHeight + 12), TrackWidth);
    }

    /// The progress (0..1) at which the thumb would be centered on `y`,
    /// given the frame the scrollbar is rendered in. Used for dragging the thumb.
    public static float ProgressAt(Rectangle frame, int y)
    {
        var track = TrackFrame(frame);
        var moveableHeight = track.Height - ThumbHeight;
        if (moveableHeight <= 0)
            return 0;
        return Math.Clamp((y - track.Y - (ThumbHeight / 2f)) / moveableHeight, 0f, 1f);
    }

    public void Render(ref DrawableBuilder UI)
    {
        var track = TrackFrame(UI.Frame);
        using (UI.Group(Geometry.Centered(UI.Frame, ArrowWidth)))
        {
            using (UI.Group(new(x: UI.Frame.X, y: UI.Frame.Y, width: ArrowWidth, height: ArrowHeight)))
            {
                UI += VisualTheme.ScrollUpSprite;

                UI += new OnEventsLayout()
                {
                    OnLeftClick = () =>
                    {
                        OnUpClick?.Invoke();
                        return true;
                    },
                };

                UI += new FocusHandlerLayout<FocusElement?>(Focus, FocusElement.UpArrow)
                {
                    DownNeighbour = FocusElement.Thumb,
                    OnUnhandledMove = (direction) => OnUnhandledMove?.Invoke(FocusElement.UpArrow, direction),
                };
            }

            using (UI.Group(track))
            {
                UI += new TextureBox(VisualTheme.ScrollBarBackSprite);

                var moveableHeight = UI.Frame.Height - ThumbHeight;
                var scrollbarY = moveableHeight * Progress;

                using (UI.Group(new(x: UI.Frame.X, y: UI.Frame.Y + (int)scrollbarY, width: TrackWidth, height: ThumbHeight)))
                {
                    UI += VisualTheme.ScrollBarFrontSprite;

                    UI += new OnEventsLayout()
                    {
                        OnLeftClick = () =>
                        {
                            OnThumbClick?.Invoke();
                            return true;
                        },
                    };

                    UI += new FocusHandlerLayout<FocusElement?>(Focus, FocusElement.Thumb)
                    {
                        UpNeighbour = FocusElement.UpArrow,
                        DownNeighbour = FocusElement.DownArrow,
                        OnUnhandledMove = (direction) => OnUnhandledMove?.Invoke(FocusElement.Thumb, direction),
                    };
                }
            }

            using (UI.Group(new(x: UI.Frame.X, y: UI.Frame.Y + UI.Frame.Height - ArrowHeight, width: ArrowWidth, height: ArrowHeight)))
            {
                UI += VisualTheme.ScrollDownSprite;

                UI += new OnEventsLayout()
                {
                    OnLeftClick = () =>
                    {
                        OnDownClick?.Invoke();
                        return true;
                    },
                };

                UI += new FocusHandlerLayout<FocusElement?>(Focus, FocusElement.DownArrow)
                {
                    UpNeighbour = FocusElement.Thumb,
                    OnUnhandledMove = (direction) => OnUnhandledMove?.Invoke(FocusElement.DownArrow, direction),
                };
            }
        }
    }
}
