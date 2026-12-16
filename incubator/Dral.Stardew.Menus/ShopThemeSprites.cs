using Dral.Sprites;
using StardewValley.Menus;

namespace Dral.Stardew.Menus;

/// The parts of the game's shop menu, as sprites
public static class ShopThemeSprites
{
    extension(ShopMenu.ShopCachedTheme theme)
    {
        public TextureSprite WindowBorderSprite => theme.WindowBorderTexture.Clip(theme.WindowBorderSourceRect);
        public TextureSprite PortraitBackgroundSprite => theme.PortraitBackgroundTexture.Clip(theme.PortraitBackgroundSourceRect);
        public TextureSprite DialogueBackgroundSprite => theme.DialogueBackgroundTexture.Clip(theme.DialogueBackgroundSourceRect);
        public TextureSprite ItemRowBackgroundSprite => theme.ItemRowBackgroundTexture.Clip(theme.ItemRowBackgroundSourceRect);
        public TextureSprite ItemIconBackgroundSprite => theme.ItemIconBackgroundTexture.Clip(theme.ItemIconBackgroundSourceRect);
        public TextureSprite ScrollUpSprite => theme.ScrollUpTexture.Clip(theme.ScrollUpSourceRect);
        public TextureSprite ScrollDownSprite => theme.ScrollDownTexture.Clip(theme.ScrollDownSourceRect);
        public TextureSprite ScrollBarFrontSprite => theme.ScrollBarFrontTexture.Clip(theme.ScrollBarFrontSourceRect);
        public TextureSprite ScrollBarBackSprite => theme.ScrollBarBackTexture.Clip(theme.ScrollBarBackSourceRect);
    }
}
