#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Of the AlternativeTexturesOutfits mod, with its default config. Only with EXTRA_MODS=AlternativeTexturesOutfits (see
/// InGameContainer/README.md), and then only these: the days go by.
static class OutfitTests
{
    public const string ModId = "dralletje.AlternativeTexturesOutfits";

    public static IEnumerable<InGameTest> Get() => [new("Outfits: raincoat when it rains, something else when it doesn't, and what the player chose stays", Days)];

    static IEnumerable<Wait> Days(TestContext ctx)
    {
        var api = ApiTests.Api(ctx);
        NPC Abigail() => ctx.NotNull(Game1.getCharacterFromName("Abigail"), "Abigail");
        var outfits = api.GetSkins(Abigail()).Where(skin => skin.PackId == VillagerPackId).ToList();
        var raincoats = outfits.Where(skin => skin.Keywords.Contains("Daily:Rain")).Select(skin => skin.Id).ToList();
        ctx.Equal(2, raincoats.Count, "Raincoats");
        ctx.Equal(3, outfits.Count, "Outfits");

        foreach (var weather in new[] { "Sun", "Rain", "Sun", "Rain", "Sun" })
        {
            foreach (var wait in SleepUntil(weather))
                yield return wait;
            var skin = api.GetSkin(Abigail());
            var isRaining = Game1.getFarm().IsRainingHere();
            ctx.Note($"Day {Game1.dayOfMonth}, {(isRaining ? "rain" : "dry")}: {skin ?? "normal"}");
            ctx.Equal(weather == "Rain", isRaining, $"Rain on day {Game1.dayOfMonth}");
            ctx.Equal(isRaining, skin is not null && raincoats.Contains(skin), $"Wears a raincoat on day {Game1.dayOfMonth}, got {skin}");

            Game1.activeClickableMenu = new DialogueBox(new Dialogue(Abigail(), null, isRaining ? "It's raining!" : "It's dry today.$h"));
            yield return Wait.Draws(90);
            Game1.activeClickableMenu = null;
        }

        /// Would never be picked on a dry day
        api.SetSkin(Abigail(), raincoats[1], OtherModsCopyOfPriority.Player);
        foreach (var wait in SleepUntil("Sun"))
            yield return wait;
        ctx.Equal(raincoats[1], api.GetSkin(Abigail()), "What the player chose, the next day");
        api.SetSkin(Abigail(), null, OtherModsCopyOfPriority.Player);
        ctx.False(raincoats.Contains(api.GetSkin(Abigail()) ?? ""), "Wears what's for today again");
    }

    static IEnumerable<Wait> SleepUntil(string weather)
    {
        var today = Game1.stats.DaysPlayed;
        /// The first days of a game always have the same weather, whatever was planned
        Game1.weatherForTomorrow = weather;
        Game1.player.isInBed.Value = true;
        Game1.currentLocation.answerDialogueAction("Sleep_Yes", []);
        yield return Wait.Until(() => Game1.stats.DaysPlayed > today && Context.IsPlayerFree, "the next morning", TimeoutTicks: 3600);
    }
}
#endif
