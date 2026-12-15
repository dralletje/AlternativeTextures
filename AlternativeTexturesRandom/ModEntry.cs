using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AlternativeTextures;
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

    void LookEverywhere(Action<object, GameLocation> forNew)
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

    void Look(GameLocation location, Action<object, GameLocation> forNew)
    {
        foreach (var thing in ThingsIn(location))
        {
            /// The dirt stays when its crop is gone, so there it's about the crop
            var identity = thing is HoeDirt dirt ? dirt.crop : thing;
            if (seen.TryGetValue(identity, out _))
                continue;
            seen.Add(identity, null);
            forNew(thing, location);
        }
    }

    static IEnumerable<object> ThingsIn(GameLocation location) =>
        location
            .terrainFeatures.Values.Where(feature => feature is not HoeDirt { crop: null })
            .Concat<object>(location.objects.Values)
            .Concat(location.furniture.AsEnumerable())
            .Concat(location.animals.Values.AsEnumerable())
            .Concat(location.characters.OfType<Monster>())
            .Concat(location.buildings.AsEnumerable());

    void GiveRandomSkin(object thing, GameLocation location)
    {
        if (!config.IsOnFor(thing) || skins.GetOwnSkin(thing) is not null)
            return;
        /// Robin sells buildings with one of the game's own looks
        if (thing is StardewValley.Buildings.Building && skins.GetSkin(thing) is not null)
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
    }
}
