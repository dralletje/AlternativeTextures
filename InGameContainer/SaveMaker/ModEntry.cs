using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Menus;

namespace SaveMaker;

/// Creates a new game from the title screen, sets the farm up for the in-game tests, saves and quits.
/// Does nothing unless SAVEMAKER_FARMER is set (the farmer's name; the save folder is named after it).
/// SAVEMAKER_RESULT, when set, is a file to write the save folder's name to.
public class ModEntry : Mod
{
    enum Phase
    {
        Title,
        WaitForDay,
        ShowFarm,
        Saving,
        Done,
    }

    Phase phase = Phase.Title;
    int ticksInPhase;
    string farmerName = "";

    /// Buildings to put on the farm, at their top-left tile: these all have vanilla skins or textures to paint.
    static readonly (string type, Point tile)[] Buildings =
    {
        ("Coop", new Point(50, 23)),
        ("Barn", new Point(42, 23)),
        ("Shed", new Point(50, 30)),
        ("Stable", new Point(44, 31)),
        ("Silo", new Point(56, 30)),
        ("Well", new Point(56, 23)),
    };

    public override void Entry(IModHelper helper)
    {
        /// SAVEMAKER_BUILDING_SIZES=Coop,Shed: log those buildings' texture and its size, then quit.
        /// For making example packs, which need the exact size of the vanilla texture.
        var sizes = Environment.GetEnvironmentVariable("SAVEMAKER_BUILDING_SIZES");
        if (!string.IsNullOrEmpty(sizes))
        {
            helper.Events.GameLoop.GameLaunched += (_, _) =>
            {
                foreach (var type in sizes.Split(','))
                {
                    if (!Game1.buildingData.TryGetValue(type, out var data))
                    {
                        Monitor.Log($"SIZE {type}: no such building", LogLevel.Alert);
                        continue;
                    }
                    var texture = Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>(data.Texture);
                    var skins = string.Join(", ", data.Skins.Select(skin => skin.Id));
                    Monitor.Log($"SIZE {type}: {data.Texture} {texture.Width}x{texture.Height}, skins: {skins}", LogLevel.Alert);
                }
                Environment.Exit(0);
            };
            return;
        }

        farmerName = Environment.GetEnvironmentVariable("SAVEMAKER_FARMER") ?? "";
        if (farmerName == "")
            return;

        Monitor.Log($"Making a save for farmer '{farmerName}'", LogLevel.Alert);
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.Saved += (_, _) => SetPhase(Phase.Done);
    }

    void SetPhase(Phase next)
    {
        Monitor.Log($"Phase: {phase} → {next}", LogLevel.Info);
        phase = next;
        ticksInPhase = 0;
    }

    void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        ticksInPhase++;
        switch (phase)
        {
            /// Let the title screen settle for a second, so the recording shows it
            case Phase.Title when Game1.activeClickableMenu is TitleMenu title && ticksInPhase > 60:
                StartNewGame(title);
                SetPhase(Phase.WaitForDay);
                break;

            case Phase.WaitForDay when Context.IsWorldReady && Context.IsPlayerFree && Game1.activeClickableMenu is null && ticksInPhase > 60:
                SetUpFarm();
                /// Not needed for the save, but it makes the recording show the buildings
                Game1.warpFarmer("Farm", 49, 29, Game1.down);
                SetPhase(Phase.ShowFarm);
                break;

            case Phase.ShowFarm when Context.IsPlayerFree && ticksInPhase > 60 * 4:
                Game1.activeClickableMenu = new SaveGameMenu();
                SetPhase(Phase.Saving);
                break;

            case Phase.Done when Game1.activeClickableMenu is not SaveGameMenu && ticksInPhase > 30:
                var folder = Constants.SaveFolderName ?? "";
                Monitor.Log($"Saved as '{folder}', quitting", LogLevel.Alert);
                var result = Environment.GetEnvironmentVariable("SAVEMAKER_RESULT");
                if (!string.IsNullOrEmpty(result))
                    File.WriteAllText(result, folder);
                Environment.Exit(0);
                break;
        }

        if (ticksInPhase > 60 * 60 * 3)
        {
            Monitor.Log($"Stuck in phase {phase} for three minutes, giving up", LogLevel.Error);
            Environment.Exit(2);
        }
    }

    /// Same as filling in the character screen and pressing OK with "skip intro" checked
    void StartNewGame(TitleMenu title)
    {
        var player = Game1.player;
        player.Name = farmerName;
        player.displayName = farmerName;
        player.farmName.Value = "Paintbrush";
        player.favoriteThing.Value = "Textures";
        player.whichPetType = "Cat";
        player.whichPetBreed = "0";
        Game1.whichFarm = Farm.default_layout;
        /// A cabin on the farm: cabins have several vanilla skins
        Game1.startingCabins = 1;
        Game1.cabinsSeparate = false;

        title.createdNewCharacter(skipIntro: true);
    }

    void SetUpFarm()
    {
        var farm = Game1.getFarm();
        foreach (var (type, tile) in Buildings)
        {
            var size = Game1.buildingData.TryGetValue(type, out var data) ? data.Size : new Point(4, 4);
            ClearArea(farm, new Rectangle(tile.X - 1, tile.Y - 1, size.X + 2, size.Y + 3));
            if (farm.buildStructure(type, new Vector2(tile.X, tile.Y), Game1.player, out var building, magicalConstruction: true, skipSafetyChecks: true))
            {
                building.daysOfConstructionLeft.Value = 0;
                Monitor.Log($"Built {type} at {tile}", LogLevel.Info);
            }
            else
                Monitor.Log($"Couldn't build {type} at {tile}", LogLevel.Warn);
        }

        /// SAVEMAKER_ITEMS: qualified item ids to put in the inventory first (right after the starting tools),
        /// e.g. the paint bucket. Their mods have to be installed while making the save.
        var extra = (Environment.GetEnvironmentVariable("SAVEMAKER_ITEMS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var id in extra)
        {
            if (ItemRegistry.Create(id, allowNull: true) is { } item)
                Game1.player.addItemToInventory(item);
            else
                Monitor.Log($"No item '{id}' (is its mod installed?)", LogLevel.Warn);
        }

        /// Stuff to paint, in the player's inventory
        foreach (var id in new[] { "(BC)13", "(BC)130", "(BC)12", "(F)0", "(F)1120" })
            Game1.player.addItemToInventory(ItemRegistry.Create(id, 5));
    }

    static void ClearArea(GameLocation location, Rectangle area)
    {
        bool Inside(Vector2 tile) => area.Contains((int)tile.X, (int)tile.Y);

        foreach (var tile in location.objects.Keys.Where(Inside).ToList())
            location.objects.Remove(tile);
        foreach (var tile in location.terrainFeatures.Keys.Where(Inside).ToList())
            location.terrainFeatures.Remove(tile);
        location.resourceClumps.RemoveWhere(clump => clump.getBoundingBox().Intersects(TileToPixels(area)));
        location.largeTerrainFeatures.RemoveWhere(feature => feature.getBoundingBox().Intersects(TileToPixels(area)));
    }

    static Rectangle TileToPixels(Rectangle area) =>
        new(area.X * Game1.tileSize, area.Y * Game1.tileSize, area.Width * Game1.tileSize, area.Height * Game1.tileSize);
}
