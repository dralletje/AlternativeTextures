using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace AlternativeTextures.PatchDrawMod.Patches.Entities;

internal class MonsterPatch(IModHelper modHelper) : PatchTemplate()
{
    private readonly Type _entity = typeof(Monster);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Monster.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(ShowTexture))
        );
        /// Many monsters (slimes, and everything that flies) have their own draw code that never gets to Monster.draw,
        /// but they all get to Monster.update.
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Monster.update), [typeof(GameTime), typeof(GameLocation)]),
            postfix: new HarmonyMethod(GetType(), nameof(ShowTexture))
        );
    }

    private static void ShowTexture(Monster __instance)
    {
        CreatureSprite.Show(
            __instance.Sprite,
            GetTextureForUse(
                __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME),
                __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION)
            )
        );
    }
}
