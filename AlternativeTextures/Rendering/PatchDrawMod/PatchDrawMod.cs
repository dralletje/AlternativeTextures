using System;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using AlternativeTextures.PatchDrawMod.Patches;
using AlternativeTextures.PatchDrawMod.Patches.Buildings;
using AlternativeTextures.PatchDrawMod.Patches.Entities;
using AlternativeTextures.PatchDrawMod.Patches.GameLocations;
using AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod;

class PatchApiContainer()
{
    internal static PatchApiContainer shared = null!;
}

/// Draws world objects with the texture stored on them: applies the Harmony patches of the game's draw methods
class PatchDrawMod(IModHelper Helper, IMonitor Monitor, IManifest ModManifest)
{
    MessageManager messageManager = new(Helper, ModManifest.UniqueID);

    public IDisposable? Entry()
    {
        PatchApiContainer.shared = new PatchApiContainer() { };

        /// Buildings keep the texture they made, so those with a seasonal one need a new one
        Helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            if (Game1.dayOfMonth != 1)
                return;
            Utility.ForEachBuilding(building =>
            {
                if (building.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME))
                    building.resetTexture();
                return true;
            });
        };

        var harmony = new Harmony(ModManifest.UniqueID);

        // Apply texture override related patches
        ApplyPatch(nameof(GameLocationPatch), () => new GameLocationPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(ObjectPatch), () => new ObjectPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FencePatch), () => new FencePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(CropPatch), () => new CropPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(GiantCropPatch), () => new GiantCropPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(GrassPatch), () => new GrassPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(TreePatch), () => new TreePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FruitTreePatch), () => new FruitTreePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(ResourceClumpPatch), () => new ResourceClumpPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(BushPatch), () => new BushPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FlooringPatch), () => new FlooringPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FurniturePatch), () => new FurniturePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(BedFurniturePatch), () => new BedFurniturePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FishTankFurniturePatch), () => new FishTankFurniturePatch(Helper).Apply(harmony));

        // Start of special objects
        ApplyPatch(nameof(ChestPatch), () => new ChestPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(CrabPotPatch), () => new CrabPotPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(IndoorPotPatch), () => new IndoorPotPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(PhonePatch), () => new PhonePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(TorchPatch), () => new TorchPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(WoodChipperPatch), () => new WoodChipperPatch(Helper).Apply(harmony));

        // Start of entity patches
        ApplyPatch(nameof(CharacterPatch), () => new CharacterPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(FarmAnimalPatch), () => new FarmAnimalPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(HorsePatch), () => new HorsePatch(Helper).Apply(harmony));
        ApplyPatch(nameof(PetPatch), () => new PetPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(MonsterPatch), () => new MonsterPatch(Helper).Apply(harmony));

        // Start of building patches
        ApplyPatch(nameof(BuildingPatch), () => new BuildingPatch(Helper).Apply(harmony));
        ApplyPatch(nameof(ShippingBinPatch), () => new ShippingBinPatch(Helper).Apply(harmony));

        Helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;

        return new ActionDisposable(() =>
        {
            Helper.Events.Multiplayer.ModMessageReceived -= OnModMessageReceived;
        });
    }

    private void ApplyPatch(string name, Action apply)
    {
        try
        {
            apply();
        }
        catch (Exception e)
        {
            Monitor.Log($"Issue with Harmony patching {name}: {e}", LogLevel.Error);
        }
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID == ModManifest.UniqueID)
        {
            messageManager.HandleIncomingMessage(e);
        }
    }
}
