using System;
using System.Collections.Generic;
using System.Linq;
using DralGeometry;
using Incubator;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using Incubator.MonoGame;

namespace AlternativeTextures.App.UI;

internal abstract class LayoutMenu() : IClickableMenu(0, 0, UiBounds.Width, UiBounds.Height), ILayout
{
    /// Method to be called when all the hover handlers have been called,
    /// and none of them claim the price, so it should reset back to `null` (or default whatever)
    protected abstract void ClearHover();

    public abstract void Render(ref DrawableBuilder UI);

    /////////////////////////////////////////

    /// Menus are drawn and receive mouse coordinates in UI space (UI scale applied),
    /// so lay out in `Game1.uiViewport` like vanilla full-screen menus do, not the raw GraphicsDevice viewport.
    static Rectangle UiBounds => new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);

    Watcher<DrawableBuilder.Result>? RenderWatcher;
    protected DrawableBuilder.Result? RenderResult = null;
    readonly RenderMemory Memory = new();
    bool ForceRender = false;

    /// Whether this menu is still shown: as the active menu, a child of it, or a GameMenu page.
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

    /// Unsubscribes the render from all states, so long-lived states (e.g. `Game2.SnappyMenus`)
    /// don't keep this menu alive. If the menu turns out to still be in use, `update` creates a new watcher.
    internal void DisposeRenderWatcher()
    {
        RenderWatcher?.Dispose();
        RenderWatcher = null;
    }

    /// Called from `exitThisMenu`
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

    /// Keeps the menu the size of the UI viewport, and re-renders when that changes.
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

        /// `gameWindowSizeChanged` isn't called when only the UI scale changes, so check every update
        UpdateSize();

        if (RenderWatcher is null)
        {
            /// When the menu is replaced without `exitThisMenu` (`Game1.activeClickableMenu = other`),
            /// the menu gets no callback. So when a state we depend on changes while we're no longer open,
            /// we unsubscribe right then, instead of staying subscribed (and alive) forever.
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
            /// Very first update (or the first after being disposed while still in use)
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
            /// Render first, so the update handlers (e.g. focus snapping) see the new frames and elements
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

        var point = new Point(x, y);
        /// Topmost (last registered) first
        var handlers = RenderResult?.HoverHandlers ?? [];
        for (var i = handlers.Count - 1; i >= 0; i--)
        {
            if (handlers[i](point))
            {
                return;
            }
        }
        ClearHover();
    }

    public override void receiveKeyPress(Keys key)
    {
        /// TODO Also pass on to menu?
        base.receiveKeyPress(key);
    }

    public override void leftClickHeld(int x, int y)
    {
        /// TODO Also pass on to menu?
        base.leftClickHeld(x, y);
    }

    public override void releaseLeftClick(int x, int y)
    {
        /// TODO Also pass on to menu?
        base.releaseLeftClick(x, y);
    }

    public override void receiveScrollWheelAction(int direction)
    {
        /// TODO Also pass on to menu?
        base.receiveScrollWheelAction(direction);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = false)
    {
        base.receiveLeftClick(x, y, playSound);
        if (Game1.activeClickableMenu == null)
            return;

        var point = new Point(x, y);
        /// Topmost (last registered) first
        var handlers = RenderResult?.LeftClickHandlers ?? [];
        for (var i = handlers.Count - 1; i >= 0; i--)
        {
            if (handlers[i](point))
            {
                return;
            }
        }
    }

    public override void applyMovementKey(int directionInt)
    {
        foreach (var handler in RenderResult?.MovementKeyHandlers ?? [])
        {
            handler(Direction.FromNumber(directionInt));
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

static class ShopCachedThemeSprites
{
    extension(ShopMenu.ShopCachedTheme theme)
    {
        // Summary:
        //     The texture for the shop window border.
        //     This should be an 18x18 pixel area.
        public TextureSprite WindowBorderSprite => theme.WindowBorderTexture.Clip(theme.WindowBorderSourceRect);

        // Summary:
        //     The texture for the NPC portrait background.
        //     This should be a 74x47 pixel area.
        public TextureSprite PortraitBackgroundSprite =>
            theme.PortraitBackgroundTexture.Clip(theme.PortraitBackgroundSourceRect);

        // Summary:
        //     The texture for the NPC dialogue background.
        //     This should be a 60x60 pixel area.
        public TextureSprite DialogueBackgroundSprite =>
            theme.DialogueBackgroundTexture.Clip(theme.DialogueBackgroundSourceRect);

        // Summary:
        //     The texture for the item row background.
        //     This should be a 15x15 pixel area.
        public TextureSprite ItemRowBackgroundSprite =>
            theme.ItemRowBackgroundTexture.Clip(theme.ItemRowBackgroundSourceRect);

        // Summary:
        //     The texture for the item row background when it is being hovered.
        //     This should be a 15x15 pixel area.
        public ClippableSprite ItemRowBackgroundHoverSprite =>
            theme
                .ItemRowBackgroundTexture.Clip(theme.ItemRowBackgroundSourceRect)
                .MultiplyColor(theme.ItemRowBackgroundHoverColor);

        // Summary:
        //     The texture for the box behind the item icons.
        //     This should be a 18x18 pixel area.
        public TextureSprite ItemIconBackgroundSprite =>
            theme.ItemIconBackgroundTexture.Clip(theme.ItemIconBackgroundSourceRect);

        // Summary:
        //     The texture for the scroll up icon.
        //     This should be a 11x12 pixel area.
        public TextureSprite ScrollUpSprite => theme.ScrollUpTexture.Clip(theme.ScrollUpSourceRect);

        // Summary:
        //     The texture for the scroll down icon.
        //     This should be a 11x12 pixel area.
        public TextureSprite ScrollDownSprite => theme.ScrollDownTexture.Clip(theme.ScrollDownSourceRect);

        // Summary:
        //     The texture for the scrollbar foreground texture.
        //     This should be a 6x10 pixel area.
        public TextureSprite ScrollBarFrontSprite => theme.ScrollBarFrontTexture.Clip(theme.ScrollBarFrontSourceRect);

        // Summary:
        //     The texture for the scrollbar background texture.
        //     This should be a 6x6 pixel area.
        public TextureSprite ScrollBarBackSprite => theme.ScrollBarBackTexture.Clip(theme.ScrollBarBackSourceRect);

        /// I'll get to fonts soon enough
        // //
        // // Summary:
        // //     The sprite text color for the dialogue text, or null for the default color.
        // public Color? DialogueColor { get; }

        // //
        // // Summary:
        // //     The sprite text shadow color for the dialogue text, or null for the default color.
        // public Color? DialogueShadowColor { get; }

        // Summary:
        //     The sprite text color for the item text, or null for the default color.
        // public Color? ItemRowTextColor { get; }
    }
}
