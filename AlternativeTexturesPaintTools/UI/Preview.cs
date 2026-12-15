using AlternativeTextures;
using Dral.Sprites;
using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;

namespace AlternativeTexturesPaintTools.UI;

static class Preview
{
    extension(LookOption option)
    {
        /// What this thing would look like. null when it can't be drawn, most likely because a mod was removed.
        public ISprite? PreviewOn(WorldObject thing)
        {
            if (Describe(option.Look, thing) is not { } drawable)
                return null;

            if (option.Skin is { } skin && skin.GetTexture(Game1.currentLocation.GetSeason()) is { } texture)
                return WithSheetOf(drawable, skin).Sprite(new Sheet(texture));

            /// Also when the skin has no texture now: the game draws its own then too
            return drawable.GameSheet(Game1.currentLocation) is { } sheet ? drawable.Sprite(sheet) : null;
        }
    }

    static DrawableWorldObject? Describe(Look look, WorldObject thing) =>
        thing switch
        {
            WorldObject.Wallpaper => new DrawableWorldObject.Wallpaper(int.TryParse(look.GameLook, out var index) ? index : 0),
            WorldObject.Floor => new DrawableWorldObject.RoomFloor(int.TryParse(look.GameLook, out var index) ? index : 0),

            _ => DrawableWorldObject.From(thing) switch
            {
                /// Textures of plants that just started growing are hard to tell apart, so show those grown
                DrawableWorldObject.FruitTree tree => tree with { GrowthStage = DrawableWorldObject.FruitTree.FullGrown },
                DrawableWorldObject.Crop crop => crop with { AllStages = true },

                DrawableWorldObject.Building building => building with { Skin = look.GameLook },

                var drawable => drawable,
            },
        };

    /// For the things whose sheets in packs are different from the game's
    static DrawableWorldObject WithSheetOf(DrawableWorldObject drawable, IAlternativeTexturesApi.ISkin skin) =>
        drawable switch
        {
            DrawableWorldObject.PlacedObject placed => placed with { SpriteSize = skin.SpriteSize },
            DrawableWorldObject.Building building => building with { Variant = Point.Zero },
            _ => drawable,
        };
}
