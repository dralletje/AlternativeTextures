using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Mods;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.Framework;

/// Something that remembers which skins were chosen for it. Rooms don't: those only have the wallpaper they have.
public interface IHasChoices : IPaintable
{
    ModDataDictionary ModData { get; }
    string ChoicesKey => ModDataKeys.CHOICES;

    /// The texture in modData: what gets drawn
    TextureIdentifierWithoutSeason? Shown { get; }

    /// What a texture that was chosen earlier means for what it is now. null when it doesn't count anymore.
    TextureIdentifierWithoutSeason? ForNow(TextureIdentifierWithoutSeason chosen) => chosen;
}

/// Which skins were chosen, and by what.
///
/// Every mod has its own choice, and there's one of the player, which goes before all others. Of the mods, the last one
/// that chose goes first. Choices of mods that aren't there anymore don't count, but stay in the save for when they return.
///
/// Drawing doesn't know about this. What has to be shown is written to the modData that always had the texture, so
/// everything that only wants to know what something looks like, can look there.
public static class Choices
{
    sealed record Choice(
        [property: JsonProperty("mod")] string Mod,
        [property: JsonProperty("player")] bool ByPlayer,
        [property: JsonProperty("name")] string Name,
        [property: JsonProperty("variation")] int Variation
    );

    /// From before choices were stored. No way to tell who made those, so they are the player's, and always count.
    const string Unknown = "";

    /// Whether the mod is there, for the host of the game
    public static Func<string, bool> IsModLoaded { get; set; } = _ => true;

    public static TextureIdentifierWithoutSeason? OfMod(IHasChoices thing, string mod) =>
        Read(thing).Where(choice => !choice.ByPlayer && choice.Mod == mod).Select(choice => TextureOf(thing, choice)).FirstOrDefault();

    public static TextureIdentifierWithoutSeason? OfPlayer(IHasChoices thing) =>
        Read(thing).Where(choice => choice.ByPlayer && Counts(choice)).Select(choice => TextureOf(thing, choice)).FirstOrDefault();

    /// null takes back the choice
    public static void Choose(IHasChoices thing, string mod, bool byPlayer, TextureIdentifierWithoutSeason? texture)
    {
        var choices = Read(thing)
            .Where(choice => byPlayer ? !choice.ByPlayer : choice.ByPlayer || choice.Mod != mod)
            /// Of the crop that was here before
            .Where(choice => TextureOf(thing, choice) is not null)
            .ToList();
        var chosen = texture is null ? null : new Choice(mod, byPlayer, texture.LegacyId, texture.Variation);
        if (chosen is not null)
            choices.Add(chosen);

        if (choices.Count > 0)
            thing.ModData[thing.ChoicesKey] = JsonConvert.SerializeObject(choices);
        else
            thing.ModData.Remove(thing.ChoicesKey);

        /// Also when it's shown already: Default takes away the game's own skin of a building
        Show(thing, choices, always: chosen is not null && First(choices, mod) == chosen, mod);
    }

    /// Mods can have been removed or added since this was saved
    public static void ShowWhatCounts(IHasChoices thing)
    {
        if (thing.ModData.ContainsKey(thing.ChoicesKey))
            Show(thing, Read(thing), always: false);
    }

    /// For everything in the game
    public static void ShowWhatCountsEverywhere()
    {
        Utility.ForEachLocation(
            location =>
            {
                if (location is Farm farm && IPaintable.From(new WorldObject.Mailbox(farm)) is IHasChoices mailbox)
                    ShowWhatCounts(mailbox);

                var pots = location.objects.Values.OfType<IndoorPot>().ToList();
                IEnumerable<TerrainFeature?> features =
                [
                    .. location.terrainFeatures.Values,
                    .. location.largeTerrainFeatures?.AsEnumerable() ?? [],
                    .. location.resourceClumps,
                    .. pots.Select(pot => pot.hoeDirt.Value),
                    .. pots.Select(pot => pot.bush.Value),
                ];
                foreach (var feature in features)
                    if (feature is not null && HasChoices(feature.modData) && IPaintable.From(feature) is IHasChoices thing)
                        ShowWhatCounts(thing);

                IEnumerable<Character> creatures = [.. location.characters, .. location.animals.Values];
                foreach (var creature in creatures)
                    if (HasChoices(creature.modData) && IPaintable.From(creature) is IHasChoices thing)
                        ShowWhatCounts(thing);

                foreach (var building in location.buildings)
                    if (HasChoices(building.modData) && IPaintable.From(building) is IHasChoices thing)
                        ShowWhatCounts(thing);
                return true;
            },
            includeInteriors: true,
            includeGenerated: true
        );
        /// Also what's placed, and what's in chests and inventories
        Utility.ForEachItem(item =>
        {
            if (item is StardewValley.Object placed && HasChoices(placed.modData) && IPaintable.From(placed) is IHasChoices thing)
                ShowWhatCounts(thing);
            return true;
        });
    }

    /// Most things don't, so this is quick for a whole save
    static bool HasChoices(ModDataDictionary modData) => modData.ContainsKey(ModDataKeys.CHOICES);

    ///////////////////////////////////////////////////////////////

    static void Show(IHasChoices thing, List<Choice> choices, bool always, string? chosenJustNow = null)
    {
        var texture = First(choices, chosenJustNow) is { } first ? TextureOf(thing, first) : null;
        if (always || texture != thing.Shown)
            thing.ApplyTexture(texture);
    }

    /// The mod that's choosing is there, also when only this player in a multiplayer game has it
    static Choice? First(List<Choice> choices, string? chosenJustNow) =>
        choices.Where(choice => Counts(choice) || choice.Mod == chosenJustNow).OrderBy(choice => choice.ByPlayer).LastOrDefault();

    static bool Counts(Choice choice) => choice.Mod == Unknown || IsModLoaded(choice.Mod);

    static TextureIdentifierWithoutSeason? TextureOf(IHasChoices thing, Choice choice) =>
        TextureIdentifierWithoutSeason.TryFromString(choice.Name, choice.Variation.ToString()) is { } texture ? thing.ForNow(texture) : null;

    static List<Choice> Read(IHasChoices thing)
    {
        if (thing.ModData.GetValueOrNull(thing.ChoicesKey) is not { } json)
            return thing.Shown is { } shown ? [new(Unknown, ByPlayer: true, shown.LegacyId, shown.Variation)] : [];
        try
        {
            return JsonConvert.DeserializeObject<List<Choice>>(json) ?? [];
        }
        catch (JsonException error)
        {
            Monitor.LogOnce($"Can't read which skins were chosen from {json}: {error.Message}", LogLevel.Warn);
            return [];
        }
    }
}
