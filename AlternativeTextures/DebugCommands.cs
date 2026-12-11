using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App.UI;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures;

/// <summary>
/// Add commands that are not AlternativeTexture dependent, just useful to test for self
/// </summary>
class DebugCommands(IModHelper Helper, IMonitor Monitor)
{
    public void Register()
    {
        Helper.ConsoleCommands.Add(
            "at_spawn_monsters",
            "Spawns monster(s) of a specified type and quantity at the current location.\n\nUsage: at_spawn_monsters [MONSTER_ID] (QUANTITY)",
            this.DebugSpawnMonsters
        );
        Helper.ConsoleCommands.Add(
            "at_spawn_gc",
            "Spawns a giant crop based given harvest product id (e.g. Melon == 254).\n\nUsage: at_spawn_gc [HARVEST_ID]",
            this.DebugSpawnGiantCrop
        );
        Helper.ConsoleCommands.Add(
            "at_spawn_rc",
            "Spawns a resource clump based given resource name (e.g. Stump).\n\nUsage: at_spawn_rc [RESOURCE_NAME]",
            this.DebugSpawnResourceClump
        );
        Helper.ConsoleCommands.Add(
            "at_spawn_child",
            "Spawns a child. Potentially buggy / gamebreaking, do not use. \n\nUsage: at_spawn_child [AGE] [IS_MALE] [SKIN_TONE]",
            this.DebugSpawnChild
        );
        Helper.ConsoleCommands.Add(
            "at_set_age",
            "Sets age for all children in location. Potentially buggy / gamebreaking, do not use. \n\nUsage: at_set_age [AGE]",
            this.DebugSetAge
        );
        Helper.ConsoleCommands.Add(
            "at_debug_gridmenu",
            "Opens a GridMenu filled with assorted game sprites, to test the GridMenu UI.\n\nUsage: at_debug_gridmenu",
            this.DebugGridMenu
        );
    }

    private void DebugSpawnMonsters(string command, string[] args)
    {
        if (args.Length == 0)
        {
            Monitor.Log($"Missing required arguments: [MONSTER_ID]", LogLevel.Warn);
            return;
        }

        var amountToSpawn = 1;
        if (args.Length > 1 && int.TryParse(args[1], out amountToSpawn) is false)
        {
            Monitor.Log($"Invalid count given for (QUANTITY)", LogLevel.Warn);
            return;
        }
        if (Type.GetType($"StardewValley.Monsters.{args[0]},Stardew Valley") is not { } monsterType)
            throw new ArgumentException($"There's no monster type StardewValley.Monsters.{args[0]}");

        Monitor.Log(Game1.player.Tile.ToString(), LogLevel.Debug);
        for (var i = 0; i < amountToSpawn; i++)
        {
            if (Activator.CreateInstance(monsterType, [Game1.player.Tile]) is not Monster monster)
                throw new InvalidOperationException($"{monsterType.Name} isn't a Monster");

            monster.Position = Game1.player.Position;
            Game1.currentLocation.characters.Add(monster);
        }
    }

    private void DebugSpawnGiantCrop(string command, string[] args)
    {
        if (args.Length == 0)
        {
            Monitor.Log($"Missing required arguments: [HARVEST_ID]", LogLevel.Warn);
            return;
        }

        if (
            !(Game1.currentLocation.GetData()?.CanPlantHere ?? Game1.currentLocation.IsFarm)
            || (Game1.currentLocation is not Farm && !Game1.currentLocation.HasMapPropertyWithValue("AllowGiantCrops"))
        )
        {
            Monitor.Log($"Command can only be used on a plantable location allowing giant crops.", LogLevel.Warn);
            return;
        }

        var gameLocation = Game1.currentLocation;

        foreach (var tile in gameLocation.terrainFeatures.Pairs.Where(t => t.Value is HoeDirt))
        {
            var crop = (tile.Value as HoeDirt)!.crop;

            if (crop is null || crop.indexOfHarvest.Value != args[0])
            {
                continue;
            }

            if (crop.TryGetGiantCrops(out var giantCrops))
            {
                var vector = crop.tilePosition;
                var point = Utility.Vector2ToPoint(vector);

                foreach (var item in giantCrops)
                {
                    var key = item.Key;
                    var value = item.Value;
                    var flag = true;

                    for (var i = point.Y; i < point.Y + value.TileSize.Y; i++)
                    {
                        for (var j = point.X; j < point.X + value.TileSize.X; j++)
                        {
                            Vector2 key2 = new(j, i);

                            if (
                                !gameLocation.terrainFeatures.TryGetValue(key2, out var terrainFeature)
                                || terrainFeature is not HoeDirt hoeDirt2
                                || hoeDirt2.crop?.indexOfHarvest.Value != crop.indexOfHarvest.Value
                            )
                            {
                                flag = false;
                                break;
                            }
                        }
                        if (!flag)
                        {
                            break;
                        }
                    }
                    if (!flag)
                    {
                        continue;
                    }
                    for (var k = point.Y; k < point.Y + value.TileSize.Y; k++)
                    {
                        for (var l = point.X; l < point.X + value.TileSize.X; l++)
                        {
                            Vector2 key3 = new(l, k);

                            ((HoeDirt)gameLocation.terrainFeatures[key3]).crop = null;
                        }
                    }
                    gameLocation.resourceClumps.Add(new GiantCrop(key, vector));
                    break;
                }
            }
        }
    }

    private void DebugSpawnResourceClump(string command, string[] args)
    {
        if (args.Length == 0)
        {
            Monitor.Log($"Missing required arguments: [RESOURCE_NAME]", LogLevel.Warn);
            return;
        }

        if (!Game1.currentLocation.IsOutdoors)
        {
            Monitor.Log($"Command can only be used outdoors.", LogLevel.Warn);
            return;
        }

        if (args[0].ToLower() != "stump")
        {
            Monitor.Log($"That resource isn't supported.", LogLevel.Warn);
            return;
        }

        Game1.currentLocation.resourceClumps.Add(new ResourceClump(600, 2, 2, Game1.player.Tile + new Vector2(1, 1)));
    }

    private void DebugSpawnChild(string command, string[] args)
    {
        if (args.Length < 3)
        {
            Monitor.Log($"Missing required arguments: [AGE] [IS_MALE] [SKIN_TONE]", LogLevel.Warn);
            return;
        }

        var age = -1;
        if (!int.TryParse(args[0], out age) || age < 0)
        {
            Monitor.Log($"Invalid number given: {args[0]}", LogLevel.Warn);
            return;
        }

        var isMale = false;
        if (args[1].ToLower() == "true")
        {
            isMale = true;
        }

        var hasDarkSkin = false;
        if (args[2].ToLower() == "dark")
        {
            hasDarkSkin = true;
        }

        var child = new Child("Test", isMale, hasDarkSkin, Game1.player)
        {
            Position = Game1.player.Position,
            Age = age,
        };
        Game1.currentLocation.characters.Add(child);
    }

    private void DebugSetAge(string command, string[] args)
    {
        if (args.Length == 0)
        {
            Monitor.Log($"Missing required arguments: [AGE]", LogLevel.Warn);
            return;
        }

        var age = -1;
        if (!int.TryParse(args[0], out age))
        {
            Monitor.Log($"Invalid number given: {args[0]}", LogLevel.Warn);
            return;
        }

        foreach (var child in Game1.currentLocation.characters.Where(c => c is Child))
        {
            child.Age = age;
        }
    }

    record AnyGridItem(string? Title, ISprite Sprite) : GridMenu.Item, IDraw
    {
        public AnyGridItem(ISprite Sprite) : this(null, Sprite) { }

        public string? DisplayName => Title;
        public string? HoverText { get; init; }
        void IDraw.Draw(SpriteBatch spriteBatch, Rectangle destinationRect)
        {
            var littleInset =
                destinationRect
                - new Padding()
                {
                    Top = 4,
                    Bottom = 0,
                    Left = 8,
                    Right = 8,
                };

            var Width = Sprite.Width * Game1.pixelZoom;
            var Height = Sprite.Height * Game1.pixelZoom;

            var x = new Rectangle(
                (littleInset.X + (littleInset.Width / 2)) - (Width / 2),
                (littleInset.Y + (littleInset.Height / 2)) - (Height / 2),
                Width,
                Height
            );

            Sprite.Draw(spriteBatch, x);
        }
    }

    private void DebugGridMenu(string command, string[] args)
    {
        List<GridMenu.Item> xs = [
            new AnyGridItem(Game1.mouseCursors_1_6.Clip(new(498, 368, 13, 9))),
            new AnyGridItem("Clock small hand", Game1.mouseCursors.Clip(Town.hourHandSource)),
            new AnyGridItem("Clock big hand", Game1.mouseCursors.Clip(Town.minuteHandSource)),
            new AnyGridItem("Clock Nub", Game1.mouseCursors.Clip(Town.clockNub)),
            new AnyGridItem("Text Balloon", Game1.mouseCursors.Clip(new(141, 465, 20, 24))),
            new AnyGridItem("Under construction Sign", Game1.mouseCursors.Clip(new(367, 309, 16, 15))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(96, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(80, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(64, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(64, 64, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(96, 64, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(80, 64, 16, 16))),
        ];
        var gridMenu = new GridMenu(
            xs,
            new(rows: 3, columns: 5),
            uiTitle: "Textures"
        );

        Game1.activeClickableMenu = gridMenu;
    }
}
