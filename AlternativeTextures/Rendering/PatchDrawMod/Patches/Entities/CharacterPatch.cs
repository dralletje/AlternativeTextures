using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;

namespace AlternativeTextures.PatchDrawMod.Patches.Entities;

internal class CharacterPatch(IModHelper modHelper) : PatchTemplate()
{
    private readonly Type _entity = typeof(Character);

    internal const string BABY_NAME_PREFIX = "Baby";
    internal const string TODDLER_NAME_PREFIX = "Toddler";

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Character.update), [typeof(GameTime), typeof(GameLocation)]),
            postfix: new HarmonyMethod(GetType(), nameof(UpdatePostfix))
        );
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Character.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );

        harmony
            .CreateReversePatcher(
                AccessTools.Method(_entity, nameof(Character.draw), [typeof(SpriteBatch)]),
                new HarmonyMethod(GetType(), nameof(DrawReversePatch))
            )
            .Patch();
    }

    private static void UpdatePostfix(Character __instance, GameTime time, GameLocation location)
    {
        if (
            !__instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME)
            || AlternativeTextures.textureManager.GetSpecificTextureModel(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME]
            )
                is null
        )
        {
            return;
        }

        var instanceName = String
            .Concat(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER],
                ".",
                $"{TextureType.Character}_{GetCharacterName(__instance)}"
            )
            .ToLower();
        var instanceSeasonName = $"{instanceName}_{Game1.GetSeasonForLocation(__instance.currentLocation)}".ToLower();
        if (
            __instance is Child child
            && !String.Equals(
                child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceName,
                StringComparison.OrdinalIgnoreCase
            )
            && !String.Equals(
                child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceSeasonName,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER],
                ".",
                $"{TextureType.Character}_{GetCharacterName(child)}"
            );
            if (
                child.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_SEASON)
                && !String.IsNullOrEmpty(__instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON])
            )
            {
                child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON] = Game1.GetSeasonForLocation(location).ToString();
                child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                    child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                    "_",
                    child.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON]
                );
            }

            __instance.Sprite.loadedTexture = String.Empty;
        }
        if (
            __instance is Horse horse
            && !String.Equals(
                horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceName,
                StringComparison.OrdinalIgnoreCase
            )
            && !String.Equals(
                horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceSeasonName,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER],
                ".",
                $"{TextureType.Character}_{GetCharacterName(horse)}"
            );
            if (
                horse.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_SEASON)
                && !String.IsNullOrEmpty(__instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON])
            )
            {
                horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON] = Game1.GetSeasonForLocation(location).ToString();
                horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                    horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                    "_",
                    horse.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON]
                );
            }

            __instance.Sprite.loadedTexture = String.Empty;
        }
    }

    private static bool DrawPrefix(Character __instance, SpriteBatch b)
    {
        /// Walking monsters end up here too, but MonsterPatch takes care of all monsters
        if (__instance is StardewValley.Monsters.Monster)
            return true;

        if (__instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME))
        {
            var textureModel = AlternativeTextures.textureManager.GetSpecificTextureModel(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME]
            );
            if (textureModel is null)
            {
                return true;
            }

            var textureVariation = Int32.Parse(__instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION]);
            if (
                textureVariation == -1
                || AlternativeTextures.modConfig.IsTextureVariationDisabled(textureModel.LegacyId, textureVariation)
            )
            {
                return true;
            }
            var textureOffset = textureModel.GetTextureOffset(textureVariation);

            __instance.Sprite.spriteTexture = textureModel.GetTexture(textureVariation);
            __instance.Sprite.sourceRect.Y =
                textureOffset
                + (
                    __instance.Sprite.currentFrame
                    * __instance.Sprite.SpriteWidth
                    / __instance.Sprite.Texture.Width
                    * __instance.Sprite.SpriteHeight
                );
        }

        return true;
    }

    public static void DrawReversePatch(Character __instance, SpriteBatch b)
    {
        throw new NotImplementedException("It's a stub!");
    }
}
