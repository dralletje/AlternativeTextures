#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;

namespace AlternativeTextures.InGameTests;

static partial class TestHelpers
{
    /// The example pack in `Mods/Examples/[AT] Example Pack`, which `just test-ingame` always installs.
    public const string ExamplePackId = "ExampleAuthor.ExampleAlternativeTexturesPack";

    /// `Mods/Examples/[AT] Test Swatches`, see SwatchTests
    public const string SwatchPackId = "dralletje.AT.TestSwatches";

    /// `Mods/Examples/[AT] Example Villager`: raincoats for Abigail
    public const string VillagerPackId = "dralletje.AT.ExampleVillager";

    internal static void RequirePack(TestContext ctx)
    {
        if (!ctx.Helper.ModRegistry.IsLoaded(SwatchPackId))
            throw ctx.Skip($"Content pack {SwatchPackId} isn't installed");
    }

    /// Warp the player (if needed) and wait until they can move again.
    public static IEnumerable<Wait> WarpTo(GameLocation location, Point tile)
    {
        if (Game1.currentLocation != location)
        {
            Game1.warpFarmer(location.NameOrUniqueName, tile.X, tile.Y, false);
        }
        else
        {
            Game1.player.setTileLocation(new Vector2(tile.X, tile.Y));
        }
        yield return Wait.Until(
            () => Game1.currentLocation == location && !Game1.isWarping && !Game1.IsFading() && Context.IsPlayerFree,
            $"warp to {location.NameOrUniqueName}"
        );
        yield return Wait.Ticks(10);
    }

    public static IEnumerable<Wait> WarpToFarm() => WarpTo(Game1.getFarm(), Game1.getFarm().GetMainFarmHouseEntry() + new Point(0, 2));

    /// A tile near <paramref name="around"/> where an object could be placed.
    public static Vector2 FindFreeTile(TestContext ctx, GameLocation location, Vector2 around)
    {
        for (var radius = 1; radius <= 8; radius++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        continue;
                    var tile = around + new Vector2(dx, dy);
                    if (
                        location.isTileOnMap(tile)
                        && !location.objects.ContainsKey(tile)
                        && !location.terrainFeatures.ContainsKey(tile)
                        && location.CanItemBePlacedHere(tile)
                    )
                        return tile;
                }
            }
        }
        throw ctx.Skip($"No free tile near {around} in {location.NameOrUniqueName}");
    }

    /// Place an object near the player, removed again when the test ends.
    public static StardewValley.Object PlaceObject(TestContext ctx, string qualifiedItemId)
    {
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        var obj = ItemRegistry.Create<StardewValley.Object>(qualifiedItemId);
        obj.TileLocation = tile;
        location.objects.Add(tile, obj);
        ctx.Defer(() => location.objects.Remove(tile));
        return obj;
    }

    /// Put a creature near the player, removed again when the test ends.
    public static T PlaceCreature<T>(TestContext ctx, T creature)
        where T : Character
    {
        var location = Game1.currentLocation;
        creature.currentLocation = location;
        creature.Position = FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(3, 2)) * Game1.tileSize;
        switch (creature)
        {
            case FarmAnimal animal:
                location.animals.Add(animal.myID.Value, animal);
                ctx.Defer(() => location.animals.Remove(animal.myID.Value));
                break;
            case NPC npc:
                location.characters.Add(npc);
                ctx.Defer(() => location.characters.Remove(npc));
                break;
        }
        return creature;
    }

    /// Not the one that walks around in this save, so it stays where it's put
    public static NPC CreateVillager() =>
        new(new AnimatedSprite("Characters\\Abigail", 0, 16, 32), Vector2.Zero, Game1.down, "Abigail");

    public static FarmAnimal CreateAnimal(string type) => new(type, Game1.Multiplayer.getNewID(), Game1.player.UniqueMultiplayerID);

    /// Temporarily change a game option; restored when the test ends.
    public static void SetOption<T>(TestContext ctx, Func<T> get, Action<T> set, T value)
    {
        var original = get();
        set(value);
        ctx.Defer(() => set(original));
    }

    /// The farm's building of this type; its skin and texture are put back when the test ends
    internal static Building FarmBuilding(TestContext ctx, string buildingType)
    {
        var building =
            Game1.getFarm().buildings.FirstOrDefault(b => b.buildingType.Value == buildingType)
            ?? throw ctx.Skip($"No {buildingType} on the farm (InGameContainer/ingame.sh make-save builds one)");
        var originalSkin = building.skinId.Value;
        var originalModData = building.modData.Pairs.ToList();
        ctx.Defer(() =>
        {
            building.skinId.Value = originalSkin;
            building.modData.Clear();
            foreach (var (key, value) in originalModData)
                building.modData[key] = value;
            building.resetTexture();
        });
        return building;
    }

    /// Where to stand to have the building in the middle of the screen: just below it
    internal static Point Below(Building building) =>
        new(building.tileX.Value + (building.tilesWide.Value / 2), building.tileY.Value + building.tilesHigh.Value + 1);
}
#endif
