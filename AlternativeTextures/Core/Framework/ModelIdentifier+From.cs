using System.Collections.Generic;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.Framework;

public static class ModelIdentifier_From
{
    /// Packs can target an item by id (`ItemId` in texture.json) instead of by name.
    /// When a pack did that for this item, use the id-based model, otherwise the name-based one.
    static ModelIdentifier ByIdOrName(TextureType type, Item item, string name)
    {
        if (AlternativeTextures.textureManager is { } manager)
        {
            foreach (var id in (string[])[item.ItemId, item.QualifiedItemId])
            {
                var byId = new ModelIdentifier { Type = type, IsName = false, String = id };
                if (manager.HasTexturesFor(byId))
                    return byId;
            }
        }
        return type.WithName(name);
    }

    extension(ModelIdentifier modelIdentifier)
    {
        public static ModelIdentifier? From(WorldObject worldObject) =>
            worldObject switch
            {
                WorldObject.Object(var @object) => From(@object),
                WorldObject.TerrainFeature(var terrainFeature) => From(terrainFeature),
                WorldObject.Floor decoration => ModelIdentifier.Floor,
                WorldObject.Wallpaper decoration => ModelIdentifier.Wallpaper,
                WorldObject.Mailbox => ModelIdentifier.Mailbox,
                WorldObject.Creature(var creature) => From(creature),
                /// TODO There was an exception to make the Tractor mod work too, lets test if that exception is still necessary
                WorldObject.Building({ buildingType.Value: "Farmhouse" }) => TextureType.Building.WithName(
                    $"Farmhouse_{Game1.MasterPlayer.HouseUpgradeLevel}"
                ),
                WorldObject.Building(var building) => TextureType.Building.WithName(building.buildingType.Value),
            };

        public static ModelIdentifier From(Building building) =>
            building switch
            {
                { buildingType.Value: "Farmhouse" } => TextureType.Building.WithName(
                    $"Farmhouse_{Game1.MasterPlayer.HouseUpgradeLevel}"
                ),
                _ => TextureType.Building.WithName(building.buildingType.Value),
            };

        public static ModelIdentifier From(StardewValley.Object obj) =>
            obj switch
            {
                { bigCraftable.Value: true } bigcraftable => ByIdOrName(
                    TextureType.Craftable,
                    obj,
                    Game1.bigCraftableData.GetValueOrNull(bigcraftable.ItemId)?.Name ?? obj.name
                ),
                Furniture furniture => ByIdOrName(
                    TextureType.Furniture,
                    obj,
                    Game1
                        .content.Load<Dictionary<string, string>>("Data\\Furniture")
                        .GetValueOrNull(furniture.ItemId)
                        ?.Split('/')[0]
                    ?? obj.name
                ),
                { } anything => ByIdOrName(
                    anything.QualifiedItemId is "(O)590" ? TextureType.ArtifactSpot : TextureType.Craftable,
                    obj,
                    Game1.objectData.GetValueOrNull(anything.ItemId)?.Name ?? obj.name
                ),
            };

        /// For what it is now: babies, adults and sheared animals have their own textures
        public static ModelIdentifier From(Character character) =>
            TextureType.Character.WithName(
                character switch
                {
                    Child { Age: >= 3 } child =>
                        $"Toddler_{(child.Gender == 0 ? "Male" : "Female")}_{(child.darkSkinned.Value ? "Dark" : "Light")}",
                    Child child => $"Baby_{(child.darkSkinned.Value ? "Dark" : "Light")}",

                    /// Ducklings look like white chicks
                    FarmAnimal animal when animal.isBaby() => $"Baby{(animal.type.Value is "Duck" ? "White Chicken" : animal.type.Value)}",
                    FarmAnimal animal
                        when !string.IsNullOrEmpty(animal.GetAnimalData()?.HarvestedTexture) && string.IsNullOrEmpty(animal.currentProduce.Value) =>
                        $"Sheared{animal.type.Value}",
                    FarmAnimal animal => animal.type.Value,

                    /// The tractor of the Tractor Mod is a horse
                    Horse horse => horse.modData.ContainsKey("Pathoschild.TractorMod") ? "Tractor" : "Horse",
                    Pet pet => pet.petType.Value,
                    _ => character.Name,
                }
            );

        /// The game doesn't name these, it only has their place in a spritesheet. The same number is something else in
        /// another sheet, like one from a mod: those are called by sheet and number, "Mods/Someone.Mod/Rocks_12".
        static string NameOf(ResourceClump clump) =>
            (clump.textureName.Value?.Replace('\\', '/') ?? "Maps/springobjects", clump.parentSheetIndex.Value) switch
            {
                ("Maps/springobjects", ResourceClump.stumpIndex) => "Stump",
                ("Maps/springobjects", ResourceClump.hollowLogIndex) => "Log",
                ("Maps/springobjects", ResourceClump.meteoriteIndex) => "Meteor",
                ("Maps/springobjects", ResourceClump.boulderIndex) => "Boulder",
                ("Maps/springobjects", ResourceClump.mineRock1Index) => "Mine Rock 1",
                ("Maps/springobjects", ResourceClump.mineRock2Index) => "Mine Rock 2",
                ("Maps/springobjects", ResourceClump.mineRock3Index) => "Mine Rock 3",
                ("Maps/springobjects", ResourceClump.mineRock4Index) => "Mine Rock 4",
                ("TileSheets/Objects_2", ResourceClump.quarryBoulderIndex) => "Quarry Boulder",
                ("TileSheets/Objects_2", ResourceClump.greenRainBush1Index) => "Green Rain Bush 1",
                ("TileSheets/Objects_2", ResourceClump.greenRainBush2Index) => "Green Rain Bush 2",
                var (sheet, index) => $"{sheet}_{index}",
            };

        public static ModelIdentifier? From(TerrainFeature terrainFeature) =>
            terrainFeature switch
            {
                GiantCrop giantCrop => TextureType.GiantCrop.WithName(giantCrop.InternalName!),

                ResourceClump clump => TextureType.ResourceClump.WithName(NameOf(clump)),

                Flooring flooring => TextureType.Flooring.WithName(flooring.InternalName),

                /// This could be just a tenerary, but it got formatter very odd, so it's a switch now
                HoeDirt hoeDirt when hoeDirt.crop is not null => (
                    /// Forage crops, like spring onions, have no seed
                    hoeDirt.crop.netSeedIndex.Value is { } seed && Game1.objectData.GetValueOrNull(seed)?.Name is { } name
                        ? TextureType.Crop.WithName(name)
                        : null
                ),

                Grass grass => TextureType.Grass.WithName("Grass"),

                Bush bush => bush.size.Value switch
                {
                    0 => TextureType.Bush.WithName("Small"),
                    1 => TextureType.Bush.WithName(bush.townBush.Value ? "Town" : "Medium"),
                    2 => TextureType.Bush.WithName("Large"),
                    3 => TextureType.Bush.WithName("Tea"),
                    4 => TextureType.Bush.WithName("Walnut"),
                    _ => null,
                },
                Tree tree => TextureType.Tree.WithName(
                    tree.treeType.Value switch
                      {
                          Tree.bushyTree => "Oak",
                          Tree.leafyTree => "Maple",
                          Tree.pineTree => "Pine",
                          Tree.mahoganyTree => "Mahogany",
                          Tree.mushroomTree => "Mushroom",
                          Tree.palmTree => "Palm_1",
                          Tree.palmTree2 => "Palm_2",
                          _ => tree.treeType.Value,
                      }
                ),

                /// Previously the code checked `Game1.fruitTreeData.ContainsKey(fruitTree.treeId.Value)` first... Not sure why
                FruitTree fruitTree => (
                    Game1.fruitTreeData.ContainsKey(fruitTree.treeId.Value)
                    && Game1.objectData.GetValueOrNull(fruitTree.treeId.Value)?.Name is { } name
                        ? TextureType.FruitTree.WithName(name)
                        : null
                ),

                /// DRAL TODO Distinguish between terrainFeature != null and no terrain at all?
                { } unknown => null,
                null => null,
            };
    }
}
