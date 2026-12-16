using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AlternativeTextures;
using Dral.Stardew;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Extensions;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;

namespace AlternativeTexturesRandom;

/// Gives everything that's new in the world a random skin.
///
/// New is what we haven't seen before: what's there when a save is loaded stays as it is. This looks instead of using
/// SMAPI's events, because there are none for crops, animals, and what's in a mine level when it's made.
public sealed class ModEntry : Mod
{
    /// On objects that got a skin from us
    const string KnownKey = "dralletje.AlternativeTexturesRandom/Known";

    IAlternativeTexturesApi skins = null!;
    Config config = new();

    /// Only the keys matter. Weak, so it doesn't keep alive what's gone from the game.
    ConditionalWeakTable<object, object?> seen = new();

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<Config>();

        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            if (helper.ModRegistry.GetApi<IAlternativeTexturesApi>("PeacefulEnd.AlternativeTextures") is not { } api)
            {
                Monitor.Log("This version of Alternative Textures doesn't let other mods choose skins, so this mod does nothing.", LogLevel.Error);
                return;
            }
            skins = api;
            helper.Events.GameLoop.SaveLoaded += (_, _) => LookEverywhere((_, _) => { });
            helper.Events.GameLoop.DayStarted += (_, _) => LookEverywhere(GiveRandomSkin);
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => seen = new();
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        };
    }

    void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        /// Ten times a second, so nothing visibly changes after it appears
        if (!e.IsMultipleOf(6) || !Context.IsWorldReady || !Context.IsMainPlayer)
            return;
        foreach (var location in Game1.getOnlineFarmers().Select(farmer => farmer.currentLocation).Distinct())
            if (location is not null)
                Look(location, GiveRandomSkin);
    }

    void LookEverywhere(Action<WorldObject, GameLocation> forNew)
    {
        if (!Context.IsMainPlayer)
            return;
        Utility.ForEachLocation(
            location =>
            {
                Look(location, forNew);
                return true;
            },
            includeInteriors: true,
            includeGenerated: true
        );
    }

    void Look(GameLocation location, Action<WorldObject, GameLocation> forNew)
    {
        foreach (var (identity, thing) in ThingsIn(location))
        {
            if (seen.TryGetValue(identity, out _))
                continue;
            seen.Add(identity, null);
            forNew(thing, location);
        }
    }

    /// With what makes it a new one
    static IEnumerable<(object Identity, WorldObject Thing)> ThingsIn(GameLocation location)
    {
        foreach (var feature in location.terrainFeatures.Values)
        {
            /// The dirt stays when its crop is gone, so there it's about the crop
            if (feature is not HoeDirt dirt)
                yield return (feature, feature);
            else if (dirt.crop is { } crop)
                yield return (crop, dirt);
        }
        foreach (var clump in location.resourceClumps)
            yield return (clump, clump);
        foreach (var placed in location.objects.Values.Concat(location.furniture.AsEnumerable()))
            yield return (placed, placed);
        foreach (var animal in location.animals.Values)
            yield return (animal, animal);
        foreach (var monster in location.characters.OfType<Monster>())
            yield return (monster, monster);
        foreach (var building in location.buildings.AsEnumerable())
            yield return (building, building);
    }

    void GiveRandomSkin(WorldObject thing, GameLocation location)
    {
        if (!config.IsOnFor(thing))
            return;
        /// It's a new object every time it's placed, but its modData comes along
        if (thing is WorldObject.Object(var known) && known.modData.ContainsKey(KnownKey))
            return;
        /// Robin sells buildings with one of the game's own looks
        if (thing is WorldObject.Building && skins.GetSkin(thing) is not null)
            return;

        var season = location.GetSeason();
        var options = skins
            .GetSkins(thing)
            .Where(skin => skin.Seasons.Contains(season) && !config.NeverPick.Contains(skin.Id) && !config.NeverPick.Contains(skin.PackId))
            .Select(skin => skin.Id)
            .ToList();
        if (options.Count == 0)
            return;
        if (config.IncludeNormalLook)
            options.Add("Default");

        skins.SetSkin(thing, Game1.random.ChooseFrom(options));
        if (thing is WorldObject.Object(var placed))
            placed.modData[KnownKey] = "true";
    }
}
