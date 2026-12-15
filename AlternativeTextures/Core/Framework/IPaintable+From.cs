using AlternativeTextures.Framework.Paintables;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.Framework;

public static class IPaintable_From
{
    extension(IPaintable paintable)
    {
        public static IPaintable From(StardewValley.Object obj) =>
            new PaintableFromModData(obj.modData) { ModelIdentifier = ModelIdentifier.From(obj) };

        public static IPaintable? From(TerrainFeature terrainFeature) =>
            ModelIdentifier.From(terrainFeature) is { } modelIdentifier
                ? terrainFeature switch
                {
                    Tree tree => new PaintableTree(tree) { ModelIdentifier = modelIdentifier },
                    HoeDirt dirt => new PaintableFromModData(dirt.modData) { ModelIdentifier = modelIdentifier, OnlyForThisModel = true },
                    _ => new PaintableFromModData(terrainFeature.modData) { ModelIdentifier = modelIdentifier },
                }
                : null;

        public static IPaintable From(Building building) =>
            new PaintableBuilding(building) { ModelIdentifier = ModelIdentifier.From(building) };

        public static IPaintable From(Character character) =>
            new PaintableFromModData(character.modData)
            {
                ModelIdentifier = ModelIdentifier.From(character),
                FollowsModel = character is not StardewValley.Monsters.Monster,
            };

        public static IPaintable? From(WorldObject worldObject) =>
            worldObject switch
            {
                WorldObject.TerrainFeature(var terrainFeature) => From(terrainFeature),
                WorldObject.Object(var @object) => From(@object),
                WorldObject.Floor decoration => new FloorDecorationPaintable(
                    decoration.Location,
                    decoration.RoomId
                ),
                WorldObject.Wallpaper decoration => new WallpaperDecorationPaintable(
                    decoration.Location,
                    decoration.RoomId
                ),
                WorldObject.Mailbox(var farm) => new MailboxPaintable(farm),
                WorldObject.Building(var building) => From(building),
                WorldObject.Creature(var creature) => From(creature),
            };
    }
}
