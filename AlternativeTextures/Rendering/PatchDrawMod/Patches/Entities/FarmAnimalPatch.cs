using System;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.Entities;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches;

internal class FarmAnimalPatch(IModHelper modHelper) : PatchTemplate()
{
    private readonly Type _entity = typeof(FarmAnimal);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_entity, nameof(FarmAnimal.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static void DrawPrefix(FarmAnimal __instance)
    {
        var name = __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME);
        var variation = __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION);

        /// The saved name is what the animal was when it got its texture. Babies, adults and sheared animals have
        /// separate textures with differently shaped sheets, so use the pack's texture for what it is now.
        var texture = name is null ? null : GetTextureForUse(name, variation, TextureType.Character.WithName(GetCharacterName(__instance)));

        CreatureSprite.Show(__instance.Sprite, texture);
    }
}
