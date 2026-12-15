using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace Dral.Stardew.Tests;

public class PlacedThingTests(GameLibrary game)
{
    static readonly int X = (int)GameLibrary.Tile.X, Y = (int)GameLibrary.Tile.Y;

    void AssertSame(string name, WorldObject thing, Action<SpriteBatch> draw, GameLocation? location = null, Point? area = null)
    {
        var drawable = DrawableWorldObject.From(thing);
        Assert.NotNull(drawable);
        var sheet = drawable.GameSheet(location);
        Assert.NotNull(sheet);
        game.AssertSame(name, drawable.Sprite(sheet), draw, area);
    }

    [Fact]
    public void Clumps() =>
        Assert.Multiple(
            [
                .. from index in new[] { 600, 602, 622, 672, 752, 754, 756, 758 }
                select (Action)(() =>
                {
                    var clump = new ResourceClump(index, 2, 2, GameLibrary.Tile);
                    AssertSame($"Clump {index}", new WorldObject.TerrainFeature(clump), clump.draw);
                }),
                () =>
                {
                    var clump = new ResourceClump(44, 2, 2, GameLibrary.Tile, textureName: "TileSheets\\Objects_2");
                    AssertSame("Clump from another sheet", new WorldObject.TerrainFeature(clump), clump.draw);
                },
            ]
        );

    [Fact]
    public void Giant_crops() =>
        Assert.Multiple(
            [
                .. from id in DataLoader.GiantCrops(Game1.content).Keys
                select (Action)(() =>
                {
                    var crop = new GiantCrop(id, GameLibrary.Tile);
                    AssertSame($"Giant crop {id}", new WorldObject.TerrainFeature(crop), crop.draw);
                }),
            ]
        );

    static Fence CreateFence(string id, int neighbours, bool open = false, bool broken = false)
    {
        var location = new GameLocation();
        var isGate = id == "325";
        Fence Add(Vector2 tile, string id, bool isGate)
        {
            var fence = new Fence(tile, id, isGate) { Location = location };
            location.objects.Add(tile, fence);
            return fence;
        }
        var fence = Add(GameLibrary.Tile, id, isGate);
        foreach (var (side, x, y) in new[] { (1, 0, -1), (2, 1, 0), (4, 0, 1), (8, -1, 0) })
            if ((neighbours & side) != 0)
                Add(GameLibrary.Tile + new Vector2(x, y), isGate ? "322" : id, false);
        fence.gatePosition.Value = open ? Fence.gateOpenedPosition : 0;
        if (broken)
            fence.health.Value = 0;
        return fence;
    }

    [Fact]
    public void Fences_and_gates() =>
        Assert.Multiple(
            [
                .. from id in DataLoader.Fences(Game1.content).Keys
                from neighbours in Enumerable.Range(0, 16)
                from open in id == "325" ? new[] { false, true } : [false]
                select (Action)(() =>
                {
                    var fence = CreateFence(id, neighbours, open);
                    AssertSame($"Fence {id} {neighbours} {(open ? "open" : "")}", new WorldObject.Object(fence), batch => fence.draw(batch, X, Y));
                }),
                () =>
                {
                    var fence = CreateFence("322", 10, broken: true);
                    AssertSame("Fence broken", new WorldObject.Object(fence), batch => fence.draw(batch, X, Y));
                },
            ]
        );

    void AssertSameObject(string name, StardewValley.Object placed)
    {
        placed.Location = new GameLocation();
        AssertSame(name, new WorldObject.Object(placed), batch => placed.draw(batch, X, Y));
    }

    [Fact]
    public void Every_big_craftable_also_when_its_on() =>
        Assert.Multiple(
            [
                .. from id in Game1.bigCraftableData.Keys
                /// These two have an empty second sprite
                from isOn in id is "90" or "MiniForge" ? new[] { false } : [false, true]
                select (Action)(() =>
                {
                    var placed = new StardewValley.Object(GameLibrary.Tile, id);
                    placed.showNextIndex.Value = isOn;
                    AssertSameObject($"Craftable {id} {(isOn ? "on" : "off")}", placed);
                }),
            ]
        );

    [Fact]
    public void Items_on_the_ground() =>
        Assert.Multiple(
            [
                .. from item in Game1.objectData
                where item.Value.Type == "Crafting" || item.Key is "590" or "SeedSpot" or "16" or "450" or "812"
                select (Action)(() =>
                    AssertSameObject($"Item {item.Key}", new StardewValley.Object(item.Key, 1) { TileLocation = GameLibrary.Tile })
                ),
            ]
        );

    [Fact]
    public void Every_piece_of_furniture_in_every_rotation()
    {
        Furniture.isDrawingLocationFurniture = true;
        Assert.Multiple(
            [
                .. from id in DataLoader.Furniture(Game1.content).Keys
                where id != "FreeCactus"
                from turns in Enumerable.Range(0, 4)
                select (Action)(() =>
                {
                    var furniture = Furniture.GetFurnitureInstance(id, GameLibrary.Tile);
                    if (turns >= Math.Max(1, furniture.rotations.Value))
                        return;
                    for (var i = 0; i < turns; i++)
                        furniture.rotate();
                    AssertSame(
                        $"Furniture {id} turned {turns}",
                        new WorldObject.Object(furniture),
                        batch => furniture.draw(batch, X, Y),
                        area: GameLibrary.Large
                    );
                }),
            ]
        );
    }

    void AssertSameBuilding(string name, Building building) =>
        AssertSame(
            $"Building {name}",
            new WorldObject.Building(building),
            batch =>
            {
                /// The greenhouse draws the tiles in front of its entrance there
                if (building is not GreenhouseBuilding)
                    building.drawBackground(batch);
                building.draw(batch);
            },
            area: GameLibrary.Large
        );

    /// Their own code draws things on top that we leave out
    static readonly string[] HasMoreOnTop = ["Gold Clock"];

    [Fact]
    public void Every_building_in_every_season_with_every_skin()
    {
        Assert.Multiple(
            [
                .. from building in Game1.buildingData
                where !HasMoreOnTop.Contains(building.Key)
                from season in Enum.GetValues<Season>()
                from skin in (building.Value.Skins ?? []).Select(skin => skin.Id).Prepend(null)
                select (Action)(() =>
                {
                    Game1.season = season;
                    var live = Building.CreateInstanceFromId(building.Key, GameLibrary.Tile);
                    live.daysOfConstructionLeft.Value = 0;
                    live.skinId.Value = skin;
                    live.resetTexture();
                    AssertSameBuilding($"{building.Key} {season} {skin}", live);
                }),
            ]
        );
    }

    [Fact]
    public void Building_with_open_doors_and_a_full_pet_bowl() =>
        Assert.Multiple(
            () =>
            {
                var barn = Building.CreateInstanceFromId("Big Barn", GameLibrary.Tile);
                barn.daysOfConstructionLeft.Value = 0;
                barn.animalDoorOpenAmount.Value = 1;
                AssertSameBuilding("barn with open doors", barn);
            },
            () =>
            {
                var bowl = (PetBowl)Building.CreateInstanceFromId("Pet Bowl", GameLibrary.Tile);
                bowl.daysOfConstructionLeft.Value = 0;
                bowl.watered.Value = true;
                AssertSameBuilding("full pet bowl", bowl);
            }
        );
}
