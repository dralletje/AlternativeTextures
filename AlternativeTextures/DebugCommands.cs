using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures;

/// Not about textures, just useful for testing
class DebugCommands(IModHelper Helper, IMonitor Monitor)
{
    /// For the console: what's wrong with how the command is used
    sealed class UsageException(string message) : Exception(message);

    public void Register()
    {
        Add("at_spawn_monsters", "[MONSTER_ID] (QUANTITY)", "Spawns monster(s) of a specified type and quantity at the current location.", SpawnMonsters);
        Add("at_spawn_gc", "[HARVEST_ID]", "Spawns a giant crop based given harvest product id (e.g. Melon == 254).", SpawnGiantCrops);
        Add("at_spawn_rc", "[RESOURCE_NAME]", "Spawns a resource clump based given resource name (e.g. Stump).", SpawnResourceClump);
        Add("at_spawn_child", "[AGE] [IS_MALE] [SKIN_TONE]", "Spawns a child. Potentially buggy / gamebreaking, do not use.", SpawnChild);
        Add("at_set_age", "[AGE]", "Sets age for all children in location. Potentially buggy / gamebreaking, do not use.", SetAge);
    }

    void Add(string name, string arguments, string description, Action<string[]> run)
    {
        var required = arguments.Split(' ').Where(argument => argument.StartsWith('[')).ToList();
        Helper.ConsoleCommands.Add(
            name,
            $"{description}\n\nUsage: {name} {arguments}",
            (_, args) =>
            {
                try
                {
                    if (args.Length < required.Count)
                        throw new UsageException($"Missing required arguments: {string.Join(' ', required)}");
                    run(args);
                }
                catch (UsageException problem)
                {
                    Monitor.Log(problem.Message, LogLevel.Warn);
                }
            }
        );
    }

    static int Number(string text) => int.TryParse(text, out var number) && number >= 0 ? number : throw new UsageException($"Invalid number given: {text}");

    static void SpawnMonsters(string[] args)
    {
        var type = Type.GetType($"StardewValley.Monsters.{args[0]},Stardew Valley") ?? throw new UsageException($"There's no monster type StardewValley.Monsters.{args[0]}");
        var amount = args.Length > 1 ? Number(args[1]) : 1;
        for (var i = 0; i < amount; i++)
        {
            if (Activator.CreateInstance(type, [Game1.player.Tile]) is not Monster monster)
                throw new UsageException($"{type.Name} isn't a Monster");
            monster.Position = Game1.player.Position;
            Game1.currentLocation.characters.Add(monster);
        }
    }

    static void SpawnGiantCrops(string[] args)
    {
        var location = Game1.currentLocation;
        if (!(location.GetData()?.CanPlantHere ?? location.IsFarm) || (location is not Farm && !location.HasMapPropertyWithValue("AllowGiantCrops")))
            throw new UsageException("Command can only be used on a plantable location allowing giant crops.");

        foreach (var dirt in location.terrainFeatures.Values.OfType<HoeDirt>().ToList())
        {
            /// A giant crop before this one can have taken it
            if (dirt.crop is not { } crop || crop.indexOfHarvest.Value != args[0] || !crop.TryGetGiantCrops(out var giantCrops))
                continue;

            foreach (var (id, data) in giantCrops)
            {
                var below = TilesOf(crop.tilePosition, data.TileSize)
                    .Select(tile => location.terrainFeatures.TryGetValue(tile, out var feature) ? feature as HoeDirt : null)
                    .ToList();
                if (below.Any(x => x?.crop?.indexOfHarvest.Value != args[0]))
                    continue;

                foreach (var taken in below)
                    taken!.crop = null;
                location.resourceClumps.Add(new GiantCrop(id, crop.tilePosition));
                break;
            }
        }
    }

    static IEnumerable<Vector2> TilesOf(Vector2 corner, Point size) =>
        from y in Enumerable.Range(0, size.Y)
        from x in Enumerable.Range(0, size.X)
        select corner + new Vector2(x, y);

    static void SpawnResourceClump(string[] args)
    {
        if (!Game1.currentLocation.IsOutdoors)
            throw new UsageException("Command can only be used outdoors.");
        if (!args[0].Equals("stump", StringComparison.OrdinalIgnoreCase))
            throw new UsageException("That resource isn't supported.");

        Game1.currentLocation.resourceClumps.Add(new ResourceClump(ResourceClump.stumpIndex, 2, 2, Game1.player.Tile + new Vector2(1, 1)));
    }

    static void SpawnChild(string[] args)
    {
        bool Is(int index, string value) => args[index].Equals(value, StringComparison.OrdinalIgnoreCase);
        Game1.currentLocation.characters.Add(
            new Child("Test", isMale: Is(1, "true"), isDarkSkinned: Is(2, "dark"), Game1.player) { Position = Game1.player.Position, Age = Number(args[0]) }
        );
    }

    static void SetAge(string[] args)
    {
        foreach (var child in Game1.currentLocation.characters.OfType<Child>())
            child.Age = Number(args[0]);
    }
}
