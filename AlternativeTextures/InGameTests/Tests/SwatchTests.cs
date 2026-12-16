#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Uses `[AT] Test Swatches` (made by InGameContainer/make-swatch-pack.py): stripes with the number of the variation on them.
/// Each one stays on screen for a moment, so you can see them in the recording of a run.
static class SwatchTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Swatches: paint the Coop with every variation (single texture.png)", ctx => PaintBuilding(ctx, "Coop", 3)),
            new("Swatches: paint the Shed with every variation (split texture_N.png)", ctx => PaintBuilding(ctx, "Shed", 2)),
            new("Swatches: paint the Cabin with every variation (Seasons: spring, summer)", ctx => PaintBuilding(ctx, "Cabin", 2)),
            new("Swatches: an upgraded building gets the pack's skin for what it is now, and another one next season", Upgrade),
            new("Swatches: Seasons limits which seasons a texture is loaded for", SeasonsLimit),
            new("Swatches: ManualVariations names and keywords end up on the textures", ManualVariations),
        ];

    internal static AlternativeTextureModel? Swatch(ModelIdentifier model, int variation, Season? season = null) =>
        AlternativeTextures.textureManager.GetTexture(new(SwatchPackId, model, variation, season ?? Game1.season));

    static IEnumerable<Wait> PaintBuilding(TestContext ctx, string buildingType, int variations)
    {
        RequirePack(ctx);
        var farm = Game1.getFarm();
        var building = FarmBuilding(ctx, buildingType);
        foreach (var wait in WarpTo(farm, Below(building)))
            yield return wait;

        var paintable = IPaintable.From(building);
        foreach (var variation in Enumerable.Range(0, variations))
        {
            var model = Swatch(paintable.ModelIdentifier, variation) ?? throw new TestFailedException($"Swatch pack has no {paintable.ModelIdentifier} variation {variation}");
            paintable.ApplyTexture(model.UniqueIdentifierWithoutSeason);

            ctx.Equal(model.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, $"Variation {variation} read back from modData");
            ctx.Equal(model, PatchTemplate.GetTextureForUse(paintable), $"Variation {variation} is what the draw patches use");
            yield return Wait.Draws(45);
        }
    }

    static IEnumerable<Wait> SeasonsLimit(TestContext ctx)
    {
        RequirePack(ctx);
        var cabin = TextureType.Building.WithName("Cabin");
        ctx.NotNull(Swatch(cabin, 0, Season.Spring), "Cabin swatch in spring");
        ctx.NotNull(Swatch(cabin, 0, Season.Summer), "Cabin swatch in summer");
        ctx.Null(Swatch(cabin, 0, Season.Fall), "Cabin swatch in fall");
        ctx.Null(Swatch(cabin, 0, Season.Winter), "Cabin swatch in winter");

        /// No Seasons in texture.json: every season
        var coop = TextureType.Building.WithName("Coop");
        foreach (var season in new[] { Season.Spring, Season.Summer, Season.Fall, Season.Winter })
            ctx.NotNull(Swatch(coop, 0, season), $"Coop swatch in {season}");
        yield break;
    }

    static IEnumerable<Wait> Upgrade(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var farm = Game1.getFarm();
        var building = new StardewValley.Buildings.Building("Shed", Game1.player.Tile + new Vector2(-2, 1));
        building.daysOfConstructionLeft.Value = 0;
        farm.buildings.Add(building);
        ctx.Defer(() => farm.buildings.Remove(building));
        IPaintable.From(building).ApplyTexture(Swatch(TextureType.Building.WithName("Shed"), 0)!.UniqueIdentifierWithoutSeason);
        yield return Wait.Ticks(2);
        ctx.Equal(new Point(112, 128), building.texture.Value.Bounds.Size, "Size of the Shed");

        /// Robin only changes this
        building.buildingType.Value = "Big Shed";
        yield return Wait.Ticks(2);
        var big = Swatch(TextureType.Building.WithName("Big Shed"), 0)!;
        ctx.Equal(big.UniqueIdentifierWithoutSeason, IPaintable.From(building).TextureIdentifier, "Skin after the upgrade");
        var frames = Enumerable.Range(0, 3).Select(frame => PixelsOf(big.GetFrame(big.AreaOf(frame, building)))(1, 1));
        ctx.True(frames.Contains(PixelsOf(building.texture.Value)(1, 1)), "It shows that skin");

        building.buildingType.Value = "Cabin";
        foreach (var season in (Season[])[Season.Spring, Season.Summer])
        {
            SetOption(ctx, () => Game1.season, value => Game1.season = value, season);
            yield return Wait.Ticks(2);
            var expected = PatchTemplate.GetTextureForUse(IPaintable.From(building))!;
            ctx.Equal(season, expected.Season, "Season of the skin");
            ctx.Equal(PixelsOf(expected.Texture)(1, 1), PixelsOf(building.texture.Value)(1, 1), $"It shows the one for {season}");
        }

        SetOption(ctx, () => Game1.season, value => Game1.season = value, Season.Fall);
        yield return Wait.Ticks(2);
        ctx.Null(PatchTemplate.GetTextureForUse(IPaintable.From(building)), "Skin for fall");
        ctx.False(building.texture.Value is Microsoft.Xna.Framework.Graphics.RenderTarget2D, "It's the game's own texture in fall");
    }

    static IEnumerable<Wait> ManualVariations(TestContext ctx)
    {
        RequirePack(ctx);
        var keg = TextureType.Craftable.WithName("Keg");
        var expected = new[] { ("Red Keg", "Red"), ("Blue Keg", "Blue"), ("Green Keg", "Green"), ("Yellow Keg", "Yellow") };
        foreach (var (variation, (name, keyword)) in expected.Select((entry, index) => (index, entry)))
        {
            var model = Swatch(keg, variation) ?? throw new TestFailedException($"Swatch pack has no Keg variation {variation}");
            ctx.Equal(name, model.DisplayName, $"Name of Keg variation {variation}");
            ctx.True(model.Keywords.Contains(keyword), $"Keg variation {variation} has its own keyword '{keyword}'");
            ctx.True(model.Keywords.Contains("Swatch"), $"Keg variation {variation} has the file's keyword 'Swatch'");
        }

        /// And they draw: a placed keg in each variation
        foreach (var wait in WarpToFarm())
            yield return wait;
        var obj = PlaceObject(ctx, "(BC)12");
        foreach (var variation in Enumerable.Range(0, expected.Length))
        {
            IPaintable.From(obj).ApplyTexture(Swatch(keg, variation)!.UniqueIdentifierWithoutSeason);
            yield return Wait.Draws(20);
        }
    }
}
#endif
