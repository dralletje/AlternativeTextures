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

namespace AlternativeTextures.PatchDrawMod;

/// Draws world objects with the texture stored on them: applies the Harmony patches of the game's draw methods
class PatchDrawMod(IModHelper Helper, IMonitor Monitor, IManifest ModManifest)
{
    static readonly PatchTemplate[] patches =
    [
        new ObjectPatch(),
        new FencePatch(),
        new CropPatch(),
        new GiantCropPatch(),
        new GrassPatch(),
        new TreePatch(),
        new FruitTreePatch(),
        new ResourceClumpPatch(),
        new BushPatch(),
        new FlooringPatch(),
        new FurniturePatch(),
        new BedFurniturePatch(),
        new FishTankFurniturePatch(),
        new ChestPatch(),
        new CrabPotPatch(),
        new IndoorPotPatch(),
        new PhonePatch(),
        new TorchPatch(),
        new WoodChipperPatch(),
        new CreaturePatch(),
        new BuildingPatch(),
        new ShippingBinPatch(),
    ];

    public void Entry()
    {
        var harmony = new Harmony(ModManifest.UniqueID);

        foreach (var patch in patches)
        {
            try
            {
                patch.Apply(harmony);
            }
            catch (Exception e)
            {
                Monitor.Log($"Issue with Harmony patching {patch.GetType().Name}: {e}", LogLevel.Error);
            }
        }
    }
}
