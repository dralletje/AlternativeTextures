using System;
using System.Collections.Generic;
using System.Linq;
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
    public override void Apply(Harmony harmony)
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
        CreatureSprite.Show(__instance.Sprite, TextureFor(__instance) is { } skin ? SheetFor(__instance, skin) : null);

    /// Conversations, shops and such all ask for the portrait here
    private static void PortraitPostfix(NPC __instance, ref Texture2D __result)
    {
        if (TextureFor(__instance) is not { } skin)
            return;
        var special = SuffixOf(__result?.Name, __instance) is { Length: > 0 } suffix ? skin.SpecialPortraits?.Get(suffix) : null;
        if ((special ?? (__instance.portraitOverridden ? null : skin.Portrait)) is { } portrait)
            __result = portrait;
    }

    /// Villagers have more sheets than one: for winter, the beach, their work, or just one cutscene. A skin can have its
    /// own version of those. When it doesn't, clothes are still replaced by the skin, but what a cutscene chose isn't:
    /// that has sprites for just that scene.
    private static Texture2D? SheetFor(Character creature, AlternativeTextureModel skin)
    {
        if (creature is not NPC { IsVillager: true } villager)
            return skin.TextureFor(creature);

        var sheet = villager.Sprite?.overrideTextureName ?? villager.Sprite?.textureName.Value;
        var suffix = SuffixOf(sheet, villager);
        if (suffix is { Length: > 0 } && skin.SpecialTextures?.Get(suffix) is { } special)
            return special;
        if (villager.spriteOverridden)
            return null;
        return !villager.EventActor || suffix is "" || IsClothes(sheet, villager) ? skin.TextureFor(creature) : null;
    }

    /// "Beach" for Characters/Abigail_Beach, "" for Characters/Abigail, null for something else entirely
    private static string? SuffixOf(string? asset, NPC villager)
    {
        if (asset is null)
            return null;
        var sheet = asset[(asset.LastIndexOfAny(['/', '\\']) + 1)..];
        var name = NPC.getTextureNameForCharacter(villager.Name);
        if (!sheet.StartsWith(name, StringComparison.OrdinalIgnoreCase))
            return null;
        return sheet.Length == name.Length ? ""
            : sheet[name.Length] == '_' ? sheet[(name.Length + 1)..]
            : null;
    }

    private static bool IsClothes(string? sheet, NPC villager) =>
        villager.GetData()?.Appearance?.Any(x => string.Equals(x.Sprite?.Replace('\\', '/'), sheet?.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase)) is true;

    private static AlternativeTextureModel? TextureFor(Character creature)
    {
        var original = creature is NPC npc && IsCopy(npc) ? Originals.GetValue(npc, FindOriginal).Creature : creature;
        var name = original.modData.GetShownName();
        var variation = original.modData.GetShownVariation();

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

    /// The game doesn't mark pets as actors
    private static bool IsCopy(NPC npc) => npc.EventActor || (npc is Pet && Game1.CurrentEvent?.actors.Contains(npc) is true);

    private static Original FindOriginal(NPC actor) => new((actor is Pet pet ? FindPet(pet) : Game1.getCharacterFromName(actor.Name)) ?? actor);

    /// The copy has another name. It's the kind of pet the player chose at first, which can have another breed by now, and
    /// they can have more pets. When there's none, like when Marnie brings it, the copy is just a pet.
    private static Pet? FindPet(Pet actor)
    {
        var pets = new List<Pet>();
        Utility.ForEachCharacter(character =>
        {
            if (character is Pet pet && pet.petType.Value == actor.petType.Value)
                pets.Add(pet);
            return true;
        });
        return pets.FirstOrDefault(pet => pet.whichBreed.Value == actor.whichBreed.Value) ?? pets.FirstOrDefault();
    }
}
