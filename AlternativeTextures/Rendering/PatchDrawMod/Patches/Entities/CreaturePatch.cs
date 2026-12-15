using System;
using System.Runtime.CompilerServices;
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

        harmony.Patch(AccessTools.PropertyGetter(typeof(NPC), nameof(NPC.Portrait)), postfix: new HarmonyMethod(GetType(), nameof(PortraitPostfix)));
    }

    private static void ShowTexture(Character __instance) =>
        CreatureSprite.Show(__instance.Sprite, IsInSpecialSheet(__instance) ? null : TextureFor(__instance));

    /// Conversations, shops and such all ask for the portrait here
    private static void PortraitPostfix(NPC __instance, ref Texture2D __result)
    {
        if (!__instance.portraitOverridden && TextureFor(__instance)?.Portrait is { } portrait)
            __result = portrait;
    }

    private static AlternativeTextureModel? TextureFor(Character creature)
    {
        var original = creature is NPC { EventActor: true } actor ? Originals.GetValue(actor, FindOriginal).Creature : creature;
        var name = original.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME);
        var variation = original.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION);

        /// The saved name is what it was when it got its texture. Babies, adults and sheared animals have separate
        /// textures with differently shaped sheets, so use the pack's texture for what it is now.
        /// See PaintableFromModData.FollowsModel: this is the same without parsing the name on every draw.
        var now = name is null || original is Monster ? null : ModelIdentifier.From(original);

        return GetTextureForUse(name, variation, now);
    }

    ///////////////////////////////////////////////////////////////

    /// Cutscenes and festivals have copies of the villagers, made from scratch. Finding the real one means going through
    /// all locations, so that's done once for each copy.
    private static readonly ConditionalWeakTable<NPC, Original> Originals = [];

    private sealed record Original(Character Creature);

    private static Original FindOriginal(NPC actor) => new(Game1.getCharacterFromName(actor.Name) ?? actor);

    /// Cutscenes can give a villager another sheet for a while, with sprites for just that scene. Those aren't in the skin.
    private static bool IsInSpecialSheet(Character creature) =>
        creature is NPC { EventActor: true, IsVillager: true, Sprite.textureName.Value: { } sheet } actor
        && !string.Equals(
            sheet.Replace('/', '\\'),
            $"Characters\\{NPC.getTextureNameForCharacter(actor.Name)}",
            StringComparison.OrdinalIgnoreCase
        );
}
