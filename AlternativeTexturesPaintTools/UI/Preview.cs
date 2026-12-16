using System.Linq;
using AlternativeTextures;
using Dral.Sprites;
using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;

namespace AlternativeTexturesPaintTools.UI;

static class Preview
{
    extension(LookOption option)
    {
        /// What this thing would look like. null when it can't be drawn, most likely because a mod was removed.
        public ISprite? PreviewOn(WorldObject thing)
        {
            if (Describe((option.Look as Look.OfGame)?.Which, thing) is not { } drawable)
                return null;

            if (option.Skin is { } skin && skin.GetCurrentTexture(thing, Game1.currentLocation.GetSeason()) is { } texture)
                return WithSheetOf(drawable, skin).Sprite(new Sheet(texture));

            /// Also when the skin has no texture now: the game draws its own then too
            return drawable.GameSheet(Game1.currentLocation) is { } sheet ? drawable.Sprite(sheet) : null;
        }
    }

    static DrawableWorldObject? Describe(string? gameLook, WorldObject thing) =>
        thing switch
        {
            WorldObject.Wallpaper => new DrawableWorldObject.Wallpaper(int.TryParse(gameLook, out var index) ? index : 0),
            WorldObject.Floor => new DrawableWorldObject.RoomFloor(int.TryParse(gameLook, out var index) ? index : 0),

            _ => DrawableWorldObject.From(thing) switch
            {
                /// Textures of plants that just started growing are hard to tell apart, so show those grown
                DrawableWorldObject.FruitTree tree => tree with { GrowthStage = DrawableWorldObject.FruitTree.FullGrown },
                DrawableWorldObject.Crop crop => crop with { AllStages = true },

                DrawableWorldObject.Building building => building with { Skin = gameLook },

                DrawableWorldObject.Creature creature => creature with { Texture = GameTexture(gameLook, thing) ?? creature.Texture },

                var drawable => drawable,
            },
        };

    /// Of a creature with one of the game's own looks, when it has several
    static string? GameTexture(string? gameLook, WorldObject thing)
    {
        switch (thing)
        {
            case WorldObject.Creature(Pet pet):
                return pet.GetPetData()?.Breeds?.FirstOrDefault(breed => breed.Id == gameLook)?.Texture;

            /// The same choice as FarmAnimal.GetTexturePath, which is only about the skin it has
            case WorldObject.Creature(FarmAnimal animal) when animal.GetAnimalData() is { } data:
                var skin = data.Skins?.FirstOrDefault(skin => skin.Id == gameLook);
                var texture = skin?.Texture ?? data.Texture;
                if (animal.currentProduce.Value is null)
                    texture = skin?.HarvestedTexture ?? data.HarvestedTexture ?? texture;
                if (animal.isBaby())
                    texture = skin?.BabyTexture ?? data.BabyTexture ?? texture;
                return texture;

            default:
                return null;
        }
    }

    /// For the things whose sheets in packs are different from the game's
    static DrawableWorldObject WithSheetOf(DrawableWorldObject drawable, IAlternativeTexturesApi.ISkin skin) =>
        drawable switch
        {
            /// An animation is instead of the game's own sprites for a machine or lamp that's on
            DrawableWorldObject.PlacedObject placed when skin.IsAnimated => placed with { SpriteSize = skin.SpriteSize, SpriteOffset = 0 },
            DrawableWorldObject.Furniture furniture when skin.IsAnimated => furniture with { Source = furniture.Source with { X = 0 } },
            DrawableWorldObject.PlacedObject placed => placed with { SpriteSize = skin.SpriteSize },
            DrawableWorldObject.Building building => building with { Variant = Point.Zero },
            _ => drawable,
        };
}
