using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;

namespace Dral.Stardew;

closed public record WorldObject
{
    // 3. Define the union variants as inner records.
    public record Object(StardewValley.Object @object) : WorldObject;

    public record TerrainFeature(StardewValley.TerrainFeatures.TerrainFeature terrainFeature) : WorldObject;

    public record Building(StardewValley.Buildings.Building building) : WorldObject;

    public record Mailbox(Farm farm) : WorldObject;

    public record Floor(DecoratableLocation Location, string RoomId) : WorldObject;

    public record Wallpaper(DecoratableLocation Location, string RoomId) : WorldObject;

    /// An animal, pet, horse, monster or person. They walk around, so they're never in what's on a tile.
    public record Creature(Character creature) : WorldObject;

    /// What's an object in the game as well can be used as it is, for example `GetSkins(Game1.getFarm().buildings[0])`
    public static implicit operator WorldObject(StardewValley.Object placed) => new Object(placed);

    public static implicit operator WorldObject(StardewValley.TerrainFeatures.TerrainFeature feature) => new TerrainFeature(feature);

    public static implicit operator WorldObject(StardewValley.Buildings.Building building) => new Building(building);

    public static implicit operator WorldObject(Character creature) => new Creature(creature);
}

public static class WorldObjectExtensions
{
    public static bool IsPositionNearMailbox(GameLocation location, Point mailboxPosition, int x, int y)
    {
        var isNearMailbox = (mailboxPosition.X == x) && (mailboxPosition.Y == y || mailboxPosition.Y == y + 1);
        return isNearMailbox;
    }

    extension(GameLocation location)
    {
        public IEnumerable<WorldObject> GetWorldObjectsAt(Tile tile)
        {
            foreach (var placedObject in location.GetObjectsAtTile(tile))
            {
                yield return new WorldObject.Object(placedObject);
            }

            if (location.GetResourceClumpAt(tile) is { } resourceClump)
            {
                yield return new WorldObject.TerrainFeature(resourceClump);
            }

            if (location.GetTerrainFeatureAtTile(tile) is { } terrainFeature)
            {
                yield return new WorldObject.TerrainFeature(terrainFeature);
            }

            if (location is DecoratableLocation decoratableLocation)
            {
                if (decoratableLocation.GetWallpaperID(tile.X, tile.Y) is { } wallId)
                {
                    yield return new WorldObject.Wallpaper(decoratableLocation, wallId);
                }
                else if (decoratableLocation.GetFloorID(tile.X, tile.Y) is { } floorId)
                {
                    yield return new WorldObject.Floor(decoratableLocation, floorId);
                }
            }

            if (location is Farm farm)
            {
                var point = farm.GetMainMailboxPosition();
                if (IsPositionNearMailbox(location, point, tile.X, tile.Y))
                {
                    yield return new WorldObject.Mailbox(farm);
                }
            }

            if (location.getBuildingAt(tile.ToVector2()) is { } building)
            {
                yield return new WorldObject.Building(building);
            }
        }
    }

    extension(WorldTile tile)
    {
        public IEnumerable<WorldObject> GetWorldObjects() => tile.Location.GetWorldObjectsAt(tile.Tile);
    }
}
