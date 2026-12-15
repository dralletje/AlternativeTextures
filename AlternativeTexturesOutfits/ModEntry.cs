using System.Collections.Generic;
using System.Linq;
using AlternativeTextures;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Extensions;

namespace AlternativeTexturesOutfits;

/// Every morning, villagers put on a random skin. What the player chose for them goes before it, see SetSkin.
public sealed class ModEntry : Mod
{
    IAlternativeTexturesApi skins = null!;
    Config config = new();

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
            helper.Events.GameLoop.DayStarted += (_, _) => DressEveryone();
        };
    }

    void DressEveryone()
    {
        if (!Context.IsMainPlayer)
            return;
        Utility.ForEachVillager(villager =>
        {
            var skin = config.NeverChange.Contains(villager.Name) ? null : PickFor(villager);
            /// Also when it's null: that takes off what they wore yesterday
            skins.SetSkin(villager, skin?.Id);
            if (skin is not null)
                Monitor.Log($"{villager.Name} wears {skin.Name ?? skin.Id} today");
            return true;
        });
    }

    /// null for their normal look
    IAlternativeTexturesApi.ISkin? PickFor(NPC villager)
    {
        var location = villager.currentLocation ?? Game1.getFarm();
        var season = location.GetSeason();
        var options = skins
            .GetSkins(villager)
            .Where(skin => skin.Seasons.Contains(season) && !config.NeverPick.Contains(skin.Id) && !config.NeverPick.Contains(skin.PackId))
            .Select(skin => (skin, tags: Tags.Of(skin)))
            .Where(option => !option.tags.Any(Tags.IsNever))
            .ToList();

        foreach (var (skin, tags) in options)
            foreach (var tag in tags.Where(tag => !Tags.IsKnown(tag)))
                Monitor.LogOnce($"{skin.PackId} has an outfit for \"{tag}\" days, which don't exist. There are: {Tags.Known}", LogLevel.Warn);

        var forToday = options.Where(option => option.tags.Any(tag => Tags.IsToday(tag, location))).Select(option => option.skin).ToList();
        var choices = forToday.Count > 0 ? forToday : options.Where(option => option.tags.Count == 0).Select(option => option.skin).ToList<IAlternativeTexturesApi.ISkin?>()!;
        if (choices.Count == 0)
            return null;
        if (forToday.Count == 0 && config.IncludeNormalLook)
            choices.Add(null!);

        /// The same when you play this day again
        return Utility.CreateDaySaveRandom(Game1.hash.GetDeterministicHashCode(villager.Name)).ChooseFrom(choices);
    }
}
