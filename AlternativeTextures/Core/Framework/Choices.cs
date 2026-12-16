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

    /// Followed by a slash and the id of the mod
    string ChoicesKey => ModDataKeys.CHOICES;

    /// The texture in modData: what gets drawn, unless this player has a local skin for it
    TextureIdentifierWithoutSeason? Shown { get; }

    /// What a texture that was chosen earlier means for what it is now. null when it doesn't count anymore.
    TextureIdentifierWithoutSeason? ForNow(TextureIdentifierWithoutSeason chosen) => chosen;

    /// For what keeps its texture instead of looking it up for each draw
    void Refresh() { }
}

/// Which skins were chosen, and by which mod.
///
/// Every mod has one choice. The one with the highest priority is shown, and of those the last one. Choices of mods that
/// aren't there anymore don't count, but stay in the save for when they return.
///
/// This is stored on the thing, and not left to the mods: in multiplayer, they're in the games of different players. Every
/// mod has its own key, so when two players change something at the same time, both choices arrive.
///
/// Drawing doesn't know about this. What has to be shown is written to the modData that always had the texture, so
/// everything that only wants to know what something looks like, can look there.
public static class Choices
{
    sealed record Choice(
        [property: JsonIgnore] string Mod,
        [property: JsonProperty("priority")] int Priority,
        /// Higher is later
        [property: JsonProperty("order")] int Order,
        [property: JsonProperty("name")] string Name,
        [property: JsonProperty("variation")] int Variation
    );

    /// From before choices were stored. No way to tell who made those, so they count as the player's, always, until the player
    /// chooses something else.
    const string Unknown = "";

    /// Whether the mod is there, for anyone in the game
    public static Func<string, bool> IsModLoaded { get; set; } = _ => true;

    /// The priority of what a player chose. Same as in the API.
    public const int Player = 100;

    /// null takes back the choice
    public static void Choose(IHasChoices thing, string mod, int priority, TextureIdentifierWithoutSeason? texture)
    {
        var before = Read(thing);
        var choices = before
            .Where(choice => choice.Mod != mod && !(choice.Mod == Unknown && priority >= Player))
            /// Of the crop that was here before
            .Where(choice => TextureOf(thing, choice) is not null)
            .ToList();
        var order = choices.Count == 0 ? 0 : choices.Max(choice => choice.Order) + 1;
        var chosen = texture is null ? null : new Choice(mod, priority, order, texture.LegacyId, texture.Variation);
        if (chosen is not null)
            choices.Add(chosen);

        foreach (var gone in before.Where(choice => choices.All(left => left.Mod != choice.Mod)))
            thing.ModData.Remove(KeyOf(thing, gone.Mod));
        /// Only what changed: another player can be changing the others
        foreach (var choice in choices.Except(before))
            thing.ModData[KeyOf(thing, choice.Mod)] = JsonConvert.SerializeObject(choice);
        /// What was there before choices were stored isn't stored as one yet
        if (choices.FirstOrDefault(choice => choice.Mod == Unknown) is { } unknown)
            thing.ModData[KeyOf(thing, Unknown)] = JsonConvert.SerializeObject(unknown);

        /// Also when it's shown already: Default takes away the game's own skin of a building
        Show(thing, choices, always: chosen is not null && First(choices, mod) == chosen, mod);
        if (Context.IsMultiplayer)
            justChosen.Add((thing, mod, Game1.ticks));
    }

    /// What was chosen here in the last seconds. Another player can have chosen at the same time, and what each of them
    /// shows is from before they knew of the other. So look again when both choices are here: all games pick the same one.
    static readonly List<(IHasChoices Thing, string Mod, int Ticks)> justChosen = [];

    const int LookAgainTicks = 60 * 5;

    /// For every tick
    public static void LookAgain()
    {
        if (justChosen.Count == 0 || Game1.ticks % 10 != 0)
            return;
        justChosen.RemoveAll(recent => !Context.IsWorldReady || Game1.ticks - recent.Ticks > LookAgainTicks);
        foreach (var (thing, mod, _) in justChosen)
            if (HasChoices(thing.ModData, thing.ChoicesKey))
                Show(thing, Read(thing), always: false, mod);
    }

    /// Mods can have been removed or added since this was saved
    public static void ShowWhatCounts(IHasChoices thing)
    {
        if (HasChoices(thing.ModData, thing.ChoicesKey))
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
    static bool HasChoices(ModDataDictionary modData, string key = ModDataKeys.CHOICES) => KeysOf(modData, key).Any();

    static IEnumerable<string> KeysOf(ModDataDictionary modData, string key) =>
        modData.Keys.Where(x => x.StartsWith(key, StringComparison.Ordinal) && x.Length > key.Length && x[key.Length] == '/');

    static string KeyOf(IHasChoices thing, string mod) => $"{thing.ChoicesKey}/{mod}";

    /// For something that becomes something else
    public static void Forget(ModDataDictionary modData)
    {
        foreach (var key in KeysOf(modData, ModDataKeys.CHOICES).ToList())
            modData.Remove(key);
    }

    ///////////////////////////////////////////////////////////////

    static void Show(IHasChoices thing, List<Choice> choices, bool always, string? chosenJustNow = null)
    {
        var texture = First(choices, chosenJustNow) is { } first ? TextureOf(thing, first) : null;
        if (always || texture != thing.Shown)
            thing.ApplyTexture(texture);
    }

    /// The mod that's choosing is there, whatever SMAPI knows of it
    static Choice? First(List<Choice> choices, string? chosenJustNow) =>
        choices.Where(choice => Counts(choice) || choice.Mod == chosenJustNow)
            .OrderBy(choice => choice.Priority)
            .ThenBy(choice => choice.Order)
            /// Two players chose at the same time
            .ThenBy(choice => choice.Mod, StringComparer.Ordinal)
            .LastOrDefault();

    static bool Counts(Choice choice) => choice.Mod == Unknown || IsModLoaded(choice.Mod);

    static TextureIdentifierWithoutSeason? TextureOf(IHasChoices thing, Choice choice) =>
        TextureIdentifierWithoutSeason.TryFromString(choice.Name, choice.Variation.ToString()) is { } texture ? thing.ForNow(texture) : null;

    static List<Choice> Read(IHasChoices thing)
    {
        var keys = KeysOf(thing.ModData, thing.ChoicesKey).ToList();
        if (keys.Count == 0)
            return thing.Shown is { } shown ? [new(Unknown, Player, 0, shown.LegacyId, shown.Variation)] : [];

        var choices = new List<Choice>();
        foreach (var key in keys)
        {
            var json = thing.ModData[key];
            try
            {
                if (JsonConvert.DeserializeObject<Choice>(json) is { } choice)
                    choices.Add(choice with { Mod = key[(thing.ChoicesKey.Length + 1)..] });
            }
            catch (JsonException error)
            {
                Monitor.LogOnce($"Can't read which skin was chosen from {json}: {error.Message}", LogLevel.Warn);
            }
        }
        return choices;
    }
}
