#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// With Pathoschild's Tractor Mod itself. Only with EXTRA_MODS=TractorMod (see InGameContainer/README.md).
static class TractorTests
{
    public const string ModId = "Pathoschild.TractorMod";
    const string GarageType = "Pathoschild.TractorMod_Stable";

    public static IEnumerable<InGameTest> Get() =>
        [
            new("Tractor: garage takes skins that packs have for a Tractor Garage, and the stable doesn't", Garage),
            new("Tractor: garage keeps a skin that was saved with its old name", SavedGarage),
            new("Tractor: tractor shows its skin over the texture of the Tractor Mod, and the horse doesn't take it", Tractor),
        ];

    static IEnumerable<Wait> Garage(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = ApiTests.Api(ctx);
        var garage = Build(ctx);
        var skins = Swatches(api, garage);
        ctx.Equal(2, skins.Count, "Skins for the garage");
        ctx.Equal(0, Swatches(api, FarmBuilding(ctx, "Stable")).Count, "Skins of the garage for the stable");
        foreach (var wait in WarpTo(Game1.getFarm(), Below(garage)))
            yield return wait;

        var normal = garage.texture.Value.Name;
        ctx.True(normal.Contains("TractorMod"), $"Starts with the texture of the Tractor Mod, got {normal}");
        foreach (var skin in skins)
        {
            ctx.True(api.SetSkin(garage, skin.Id, OtherModsCopyOfPriority.Player), "The garage takes the skin");
            yield return Wait.Draws(45);
            ctx.Equal(skin.Id, api.GetSkin(garage), "Skin of the garage");
            ctx.True(SamePixels(skin.GetTexture(Game1.season)!, garage.texture.Value), "The garage has the texture of the skin");
        }
        api.SetSkin(garage, null, OtherModsCopyOfPriority.Player);
        yield return Wait.Draws(45);
        ctx.Equal(normal, garage.texture.Value.Name, "Texture without a skin");
    }

    static IEnumerable<Wait> SavedGarage(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = ApiTests.Api(ctx);
        var garage = Build(ctx);
        foreach (var wait in WarpTo(Game1.getFarm(), Below(garage)))
            yield return wait;
        garage.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER] = SwatchPackId;
        garage.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = $"{SwatchPackId}.Building_Tractor Garage";
        garage.modData[ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION] = "1";
        garage.resetTexture();
        yield return Wait.Draws(45);
        var expected = Swatches(api, garage)[1];
        ctx.Equal(expected.Id, api.GetSkin(garage), "Skin of the garage");
        ctx.True(SamePixels(expected.GetTexture(Game1.season)!, garage.texture.Value), "The garage has the texture of the skin");
    }

    static IEnumerable<Wait> Tractor(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = ApiTests.Api(ctx);
        var garage = Build(ctx);
        foreach (var wait in WarpTo(Game1.getFarm(), Below(garage)))
            yield return wait;
        /// What happens every morning. The Tractor Mod sees that it belongs to a garage, and makes it a tractor.
        garage.grabHorse();
        yield return Wait.Ticks(60);
        var tractor = ctx.NotNull(garage.getStableHorse(), "The tractor");
        var normal = tractor.Sprite.Texture.Name;
        ctx.True(normal.Contains("TractorMod"), $"Starts with the texture of the Tractor Mod, got {normal}");

        /// Next to the garage, to see it well
        tractor.Position = new Vector2(garage.tileX.Value + garage.tilesWide.Value + 1, garage.tileY.Value + 2) * Game1.tileSize;
        var skins = Swatches(api, tractor);
        ctx.Equal(2, skins.Count, "Skins for the tractor");
        ctx.Equal(0, Swatches(api, new Horse(System.Guid.NewGuid(), 0, 0)).Count, "Skins of the tractor for a horse");

        foreach (var skin in skins)
        {
            ctx.True(api.SetSkin(tractor, skin.Id, OtherModsCopyOfPriority.Player), "The tractor takes the skin");
            /// The Tractor Mod sets its own texture again twice a second
            for (var i = 0; i < 100; i++)
            {
                yield return Wait.Draws(1);
                if (i > 2)
                    ctx.Equal(skin.GetTexture(Game1.season)!.Name, tractor.Sprite.Texture.Name, $"Texture of the tractor, {i} draws later");
            }
        }

        api.SetSkin(tractor, null, OtherModsCopyOfPriority.Player);
        yield return Wait.Draws(45);
        ctx.Equal(normal, tractor.Sprite.Texture.Name, "Texture without a skin");
    }

    static List<IOtherModsCopyOfTheApi.ISkin> Swatches(IOtherModsCopyOfTheApi api, WorldObject thing) => api.GetSkins(thing).Where(skin => skin.PackId == SwatchPackId).ToList();

    static bool SamePixels(Microsoft.Xna.Framework.Graphics.Texture2D one, Microsoft.Xna.Framework.Graphics.Texture2D other)
    {
        if (one.Bounds != other.Bounds)
            return false;
        var (a, b) = (new Color[one.Width * one.Height], new Color[other.Width * other.Height]);
        one.GetData(a);
        other.GetData(b);
        return a.SequenceEqual(b);
    }

    /// A finished garage, gone again when the test ends
    static Stable Build(TestContext ctx)
    {
        var farm = Game1.getFarm();
        for (var radius = 4; radius < 30; radius++)
        {
            foreach (var x in new[] { -radius, radius })
            {
                var tile = Game1.player.Tile + new Vector2(x, 4);
                if (!farm.buildStructure(GarageType, tile, Game1.player, out var building, magicalConstruction: true))
                    continue;
                ctx.Defer(() => farm.destroyStructure(building));
                building.daysOfConstructionLeft.Value = 0;
                return building as Stable ?? throw new TestFailedException($"The garage is a {building.GetType()}");
            }
        }
        throw ctx.Skip("No room for a garage");
    }
}
#endif
