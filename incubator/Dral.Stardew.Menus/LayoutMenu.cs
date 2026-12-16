using System;
using System.Collections.Generic;
using System.Linq;
using Dral.Sprites;
using DralGeometry;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace Dral.Stardew.Menus;

public abstract class LayoutMenu() : IClickableMenu(0, 0, UiBounds.Width, UiBounds.Height), ILayout
{
    /// The mouse isn't over anything that wants to know
    protected abstract void ClearHover();

    public abstract void Render(ref DrawableBuilder UI);

    /// Whether the cursor jumps to what has focus. Follows the game's option, so menus render again when it changes.
    public static readonly State<bool> SnappyMenus = new(Game1.options?.SnappyMenus ?? false);

    /// Call this once, before opening any menu
    public static void Start(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicking += (_, _) =>
        {
            if (Game1.options is { } options && SnappyMenus.Value != options.SnappyMenus)
                SnappyMenus.Value = options.SnappyMenus;
        };

        /// A menu that's replaced by setting `Game1.activeClickableMenu` isn't told
        helper.Events.Display.MenuChanged += (_, e) =>
        {
            if (e.OldMenu is LayoutMenu closed && closed != e.NewMenu)
                closed.DisposeRenderWatcher();
        };
    }

    /////////////////////////////////////////

    /// The game draws menus and gives mouse positions with the UI scale applied
    static Rectangle UiBounds => new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);

    Watcher<DrawableBuilder.Result>? RenderWatcher;
    protected DrawableBuilder.Result? RenderResult = null;
    readonly RenderMemory Memory = new();
    bool ForceRender = false;

    /// As the active menu, a child of it, or a page of the game's own menu
    bool IsStillOpen()
    {
        if (Game1.activeClickableMenu is GameMenu gameMenu && gameMenu.GetCurrentPage() == this)
            return true;
        for (var menu = Game1.activeClickableMenu; menu is not null; menu = menu.GetChildMenu())
        {
            if (menu == this)
                return true;
        }
        return false;
    }

    /// So that SnappyMenus and such don't keep this menu alive. When it's still used after all, `update` makes a new one.
    internal void DisposeRenderWatcher()
    {
        RenderWatcher?.Dispose();
        RenderWatcher = null;
    }

    protected override void cleanupBeforeExit()
    {
        base.cleanupBeforeExit();
        DisposeRenderWatcher();
    }

    public override void emergencyShutDown()
    {
        base.emergencyShutDown();
        DisposeRenderWatcher();
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        UpdateSize();
    }

    void UpdateSize()
    {
        var bounds = UiBounds;
        if (xPositionOnScreen != 0 || yPositionOnScreen != 0 || width != bounds.Width || height != bounds.Height)
        {
            xPositionOnScreen = 0;
            yPositionOnScreen = 0;
            width = bounds.Width;
            height = bounds.Height;
            ForceRender = true;
        }
    }

    DrawableBuilder.Result RenderNow()
    {
        var builder = new DrawableBuilder(UiBounds, memory: Memory);
        this.Render(ref builder);
        return builder.Finish();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        /// `gameWindowSizeChanged` isn't called when only the UI scale changes
        UpdateSize();

        if (RenderWatcher is null)
        {
            /// We're not always told when the menu closes, so this also stops when something changes after that
            RenderWatcher = new(
                RenderNow,
                onChange: () =>
                {
                    if (!IsStillOpen())
                        DisposeRenderWatcher();
                }
            );
            ForceRender = false;
            RenderResult = RenderWatcher.Value;
            RunUpdateHandlers(isFirst: true);
        }

        foreach (var handler in RenderResult?.TickHandlers ?? [])
        {
            handler(time);
        }

        /// Tick handlers might have closed (and thus disposed) us
        if (RenderWatcher is not null && (RenderWatcher.HasChanges || ForceRender))
        {
            ForceRender = false;
            /// Before the update handlers: those need the new frames, to snap to
            RenderResult = RenderWatcher.Run();
            RunUpdateHandlers(isFirst: false);
        }
    }

    void RunUpdateHandlers(bool isFirst)
    {
        foreach (var handler in RenderResult?.UpdateHandlers ?? [])
        {
            handler(isFirst);
        }
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        if (Game1.IsFading())
        {
            ClearHover();
            return;
        }

        if (!Handle(RenderResult?.HoverHandlers, new(x, y)))
            ClearHover();
    }

    /// The last one first: that's on top
    static bool Handle(List<Func<Point, bool>>? handlers, Point point) =>
        handlers is not null && handlers.AsEnumerable().Reverse().Any(handler => handler(point));

    /// TODO Also pass key presses, dragging, releasing and the scroll wheel on to what's in the menu?

    public override void receiveLeftClick(int x, int y, bool playSound = false)
    {
        base.receiveLeftClick(x, y, playSound);
        if (Game1.activeClickableMenu is not null)
            Handle(RenderResult?.LeftClickHandlers, new(x, y));
    }

    public override void applyMovementKey(int directionInt)
    {
        var direction = Direction.FromNumber(directionInt);
        foreach (var handler in RenderResult?.MovementKeyHandlers ?? [])
        {
            handler(direction);
        }
    }

    public override void draw(SpriteBatch batch)
    {
        if (!Game1.dialogueUp && !Game1.IsFading())
        {
            new DrawableGroup(RenderResult?.Drawables ?? []).Draw(batch, UiBounds);
        }
    }
}
