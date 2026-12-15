using AlternativeTextures.Framework;
using Dral.Sprites;
using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;

namespace AlternativeTextures.Framework.Paintable;

static class DrawPaintable
{
    /// What this thing would look like with this texture. null when it can't be drawn, most likely because a mod was removed.
    public static ISprite? PreviewTexture(UniqueTextureIdentifier textureIdentifier, WorldObject related)
    {
        if (Describe(textureIdentifier, related) is not { } drawable)
            return null;

        if (!textureIdentifier.IsDefault && AlternativeTextures.textureManager.GetTexture(textureIdentifier) is { } model)
            return WithSheetOf(drawable, model).Sprite(new Sheet(model.Texture));

        /// Also when the texture isn't there (most likely its pack was removed): the game draws its own then too
        return drawable.GameSheet(Game1.currentLocation) is { } sheet ? drawable.Sprite(sheet) : null;
    }

    static DrawableWorldObject? Describe(UniqueTextureIdentifier textureIdentifier, WorldObject related) =>
        related switch
        {
            /// The game has many of these, so "Default" says which one
            WorldObject.Wallpaper => new DrawableWorldObject.Wallpaper(textureIdentifier.IsDefault ? textureIdentifier.Variation : 0),
            WorldObject.Floor => new DrawableWorldObject.RoomFloor(textureIdentifier.IsDefault ? textureIdentifier.Variation : 0),

            _ => DrawableWorldObject.From(related) switch
            {
                /// Textures of plants that just started growing are hard to tell apart, so show those grown
                DrawableWorldObject.FruitTree tree => tree with { GrowthStage = DrawableWorldObject.FruitTree.FullGrown },
                DrawableWorldObject.Crop crop => crop with { AllStages = true },

                /// The game's own skins are "Default" too, with the skin as their owner
                DrawableWorldObject.Building building => building with
                {
                    Skin = textureIdentifier.Owner is AlternativeTextures.DEFAULT_OWNER ? null : textureIdentifier.Owner,
                },

                var drawable => drawable,
            },
        };

    /// For the things whose sheets in packs are different from the game's
    static DrawableWorldObject WithSheetOf(DrawableWorldObject drawable, AlternativeTextureModel model) =>
        drawable switch
        {
            DrawableWorldObject.PlacedObject placed => placed with { SpriteSize = new(model.TextureWidth, model.TextureHeight) },
            DrawableWorldObject.Building building => building with { Variant = Point.Zero },
            _ => drawable,
        };
}
