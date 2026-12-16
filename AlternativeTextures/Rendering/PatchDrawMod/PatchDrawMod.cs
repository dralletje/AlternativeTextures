using System;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using AlternativeTextures.PatchDrawMod.Patches;
using AlternativeTextures.PatchDrawMod.Patches.Buildings;
using AlternativeTextures.PatchDrawMod.Patches.Entities;
using AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod;

/// Draws world objects with the texture stored on them: applies the Harmony patches of the game's draw methods
class PatchDrawMod(IModHelper Helper, IMonitor Monitor, IManifest ModManifest)
{
    public void Entry()
    {
        /// Buildings keep the texture they made, so those with a seasonal one need a new one
        Helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            if (Game1.dayOfMonth != 1)
                return;
            Utility.ForEachBuilding(building =>
            {
                if (building.modData.HasShownSkin())
                    building.resetTexture();
                return true;
            });
        };

        var harmony = new Harmony(ModManifest.UniqueID);

        // Apply texture override related patches
        ApplyPatch(nameof(ObjectPatch), () => new ObjectPatch().Apply(harmony));
        ApplyPatch(nameof(FencePatch), () => new FencePatch().Apply(harmony));
        ApplyPatch(nameof(CropPatch), () => new CropPatch().Apply(harmony));
        ApplyPatch(nameof(GiantCropPatch), () => new GiantCropPatch().Apply(harmony));
        ApplyPatch(nameof(GrassPatch), () => new GrassPatch().Apply(harmony));
        ApplyPatch(nameof(TreePatch), () => new TreePatch().Apply(harmony));
        ApplyPatch(nameof(FruitTreePatch), () => new FruitTreePatch().Apply(harmony));
        ApplyPatch(nameof(ResourceClumpPatch), () => new ResourceClumpPatch().Apply(harmony));
        ApplyPatch(nameof(BushPatch), () => new BushPatch().Apply(harmony));
        ApplyPatch(nameof(FlooringPatch), () => new FlooringPatch().Apply(harmony));
        ApplyPatch(nameof(FurniturePatch), () => new FurniturePatch().Apply(harmony));
        ApplyPatch(nameof(BedFurniturePatch), () => new BedFurniturePatch().Apply(harmony));
        ApplyPatch(nameof(FishTankFurniturePatch), () => new FishTankFurniturePatch().Apply(harmony));

        // Start of special objects
        ApplyPatch(nameof(ChestPatch), () => new ChestPatch().Apply(harmony));
        ApplyPatch(nameof(CrabPotPatch), () => new CrabPotPatch().Apply(harmony));
        ApplyPatch(nameof(IndoorPotPatch), () => new IndoorPotPatch().Apply(harmony));
        ApplyPatch(nameof(PhonePatch), () => new PhonePatch().Apply(harmony));
        ApplyPatch(nameof(TorchPatch), () => new TorchPatch().Apply(harmony));
        ApplyPatch(nameof(WoodChipperPatch), () => new WoodChipperPatch().Apply(harmony));

        // Start of entity patches
        ApplyPatch(nameof(CreaturePatch), () => new CreaturePatch().Apply(harmony));

        // Start of building patches
        ApplyPatch(nameof(BuildingPatch), () => new BuildingPatch().Apply(harmony));
        ApplyPatch(nameof(ShippingBinPatch), () => new ShippingBinPatch().Apply(harmony));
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
}
