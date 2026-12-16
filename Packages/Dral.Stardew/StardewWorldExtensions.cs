using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace Dral.Stardew;

public static class StardewWorldExtensions
{
    extension(GameLocation location)
    {
        public TerrainFeature? GetTerrainFeatureAtTile(Tile tile)
        {
            var position = tile.ToVector2();
            return location.terrainFeatures.GetValueOrNull(position)
                ?? location.largeTerrainFeatures?.FirstOrDefault(feature => feature?.Tile == position);
        }

        /// What the player most likely means goes first: what's on a table, then furniture, and rugs last
        public List<Object> GetObjectsAtTile(Tile tile)
        {
            var (x, y) = (tile.X * Game1.tileSize, tile.Y * Game1.tileSize);
            var furniture = location.furniture.Where(item => item.boundingBox.Value.Contains(x, y)).ToList();

            List<Object> objects =
            [
                .. furniture.Select(item => item.heldObject.Value).Where(held => held is not null),
                .. furniture.Where(item => item.furniture_type.Value != Furniture.rug),
            ];
            if (location.objects.GetValueOrDefault(tile.ToVector2()) is { } placed)
                objects.Add(placed);
            /// The game's own answer, for rugs and what we might have missed
            if (location.getObjectAtTile(tile.X, tile.Y) is { } other && !objects.Contains(other))
                objects.Add(other);
            return objects;
        }

        public ResourceClump? GetResourceClumpAt(Tile tile) =>
            location.resourceClumps.FirstOrDefault(r => r.occupiesTile(tile.X, tile.Y));
    }

    extension(GiantCrop giantCrop)
    {
        public string? InternalName => giantCrop.GetData() is { } data ? ItemRegistry.GetData(data.FromItemId)?.InternalName ?? "" : null;
    }

    extension(Flooring floor)
    {
        public string InternalName => ItemRegistry.GetData(floor.GetData()?.ItemId)?.InternalName ?? "";
    }
}
