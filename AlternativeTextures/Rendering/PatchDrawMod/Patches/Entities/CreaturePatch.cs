using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Monsters;

namespace AlternativeTextures.PatchDrawMod.Patches.Entities;

/// Everything that walks, flies or crawls
internal class CreaturePatch : PatchTemplate
{
    internal void Apply(Harmony harmony)
    {
        var show = new HarmonyMethod(GetType(), nameof(ShowTexture));

        /// The ones with their own draw that don't get to Character.draw. Horses, children and villagers do.
        foreach (var type in (Type[])[typeof(Character), typeof(FarmAnimal), typeof(Pet), typeof(Monster)])
            harmony.Patch(AccessTools.Method(type, nameof(Character.draw), [typeof(SpriteBatch)]), prefix: show);

        /// Many monsters (slimes, and everything that flies) have their own draw code that never gets to Monster.draw,
        /// but they all get to Monster.update.
        harmony.Patch(AccessTools.Method(typeof(Monster), nameof(Monster.update), [typeof(GameTime), typeof(GameLocation)]), postfix: show);
    }

    private static void ShowTexture(Character __instance)
    {
        var name = __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME);
        var variation = __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION);

        /// The saved name is what it was when it got its texture. Babies, adults and sheared animals have separate
        /// textures with differently shaped sheets, so use the pack's texture for what it is now.
        /// See PaintableFromModData.FollowsModel: this is the same without parsing the name on every draw.
        var now = name is null || __instance is Monster ? null : ModelIdentifier.From(__instance);

        CreatureSprite.Show(__instance.Sprite, GetTextureForUse(name, variation, now));
    }
}
