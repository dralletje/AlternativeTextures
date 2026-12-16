#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Buildings;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Paint things on the farm and let the draw patches run over them.
static class WorldTests
{
    const string Furnace = "(BC)13";

    public static IEnumerable<InGameTest> Get() =>
        [
            new("World: paint a placed object, draw it, and clear it again", PaintPlacedObject),
            new("World: broken or unknown modData draws without errors", BrokenModData),
            new("World: building skins and the 'Default' entry", BuildingSkins),
            new("World: something looks normal in a season its texture isn't for", OtherSeason),
            new("World: next crop on the same dirt doesn't get the texture of the previous one", NextCrop),
            new("World: painted things don't create textures every frame", NoPerFrameTextures),
            new("World: textures that target an item by ItemId apply, survive a reload, and draw", ItemIdTextures),
            new("World: painted furniture shows its skin in hand, before it's placed", FurnitureInHand),
        ];

    static IEnumerable<Wait> OtherSeason(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var fence = new Fence(default, "322", false);
        /// The third wood fence in the example pack isn't there in spring
        IPaintable.From(fence).ApplyTexture(new(ExamplePackId, TextureType.Craftable.WithName("Wood Fence"), 2));
        SetOption(ctx, () => Game1.season, value => Game1.season = value, Season.Spring);

        ctx.Equal(fence.fenceTexture.Value, DrawRecorder.Record(batch => fence.draw(batch, 0, 0)).Single().Texture, "Texture of the fence in spring");
        Game1.season = Season.Fall;
        var fall = ctx.NotNull(PatchTemplate.GetTextureForUse(IPaintable.From(fence)), "Texture of the fence for fall");
        ctx.Equal(fall.Texture, DrawRecorder.Record(batch => fence.draw(batch, 0, 0)).Single().Texture, "Texture of the fence in fall");
    }

    static IEnumerable<Wait> NextCrop(TestContext ctx)
    {
        var dirt = new HoeDirt(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) };
        var poppy = ctx.NotNull(ExampleTexture(TextureType.Crop.WithName("Poppy Seeds"), 0), "Poppy in the example pack");
        IPaintable.From(dirt)!.ApplyTexture(poppy.UniqueIdentifierWithoutSeason);
        ctx.Equal(poppy, PatchTemplate.GetTextureForUse(IPaintable.From(dirt)), "Texture of the poppy");

        dirt.crop = new Crop("472", 1, 1, Game1.getFarm());
        ctx.Null(PatchTemplate.GetTextureForUse(IPaintable.From(dirt)), "Texture of the parsnip");
        yield break;
    }

    /// Added to Data/Furniture by `[CP] Content Patcher Example`; `[AT] Example Pack` has a texture with
    /// `"ItemId": "PeacefulEnd.AlternativeTextures_TestChair"` for it.
    const string TestChairId = "PeacefulEnd.AlternativeTextures_TestChair";

    static IEnumerable<Wait> ItemIdTextures(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        if (ItemRegistry.Create($"(F){TestChairId}", allowNull: true) is not StardewValley.Objects.Furniture chair)
            throw ctx.Skip("The example Content Patcher pack didn't add the test chair");

        var location = Game1.currentLocation;
        chair.TileLocation = FindFreeTile(ctx, location, Game1.player.Tile);
        location.furniture.Add(chair);
        ctx.Defer(() => location.furniture.Remove(chair));

        var paintable = IPaintable.From(chair);
        ctx.Equal(
            new ModelIdentifier { Type = TextureType.Furniture, IsName = false, String = TestChairId },
            paintable.ModelIdentifier,
            "Model of the test chair is id-based"
        );

        var available = AlternativeTextures.textureManager.GetTexturesForModel(paintable.ModelIdentifier, Game1.season);
        ctx.True(available.Count > 1, $"The pack has textures for it (got {available.Count} entries)");

        var model = ExampleTexture(paintable.ModelIdentifier, 1) ?? throw ctx.Skip("Example pack has no ItemId texture variation 1");
        paintable.ApplyTexture(model.UniqueIdentifierWithoutSeason);

        /// TextureIdentifier is parsed back from modData, like after loading a save
        ctx.Equal(model.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, "Texture read back from modData");
        ctx.Equal(model, PatchTemplate.GetTextureForUse(paintable), "Texture the draw patches will use");
        yield return Wait.Draws(5);
    }

    /// The preview of where it goes. It's the furniture itself, so it has its skin when it was picked up.
    static IEnumerable<Wait> FurnitureInHand(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var api = new AlternativeTexturesApi(AlternativeTextures.MOD_ID);
        foreach (var name in (string[])["Strawberry Double Bed", "Tree of the Winter Star"])
        {
            var id = Game1.content.Load<Dictionary<string, string>>("Data\\Furniture").First(pair => pair.Value.StartsWith($"{name}/")).Key;
            var furniture = StardewValley.Objects.Furniture.GetFurnitureInstance(id);
            api.SetSkin(furniture, api.GetSkins(furniture).First(skin => skin.PackId == ExamplePackId).Id);

            var drawn = DrawRecorder.Record(batch => furniture.draw(batch, 5, 5, 0.5f));
            ctx.Equal(1, drawn.Count, $"Sprites of {name}");
            ctx.Equal(PatchTemplate.GetTextureForUse(IPaintable.From(furniture))!.TextureFor(furniture), drawn[0].Texture, $"Texture of {name}");
            ctx.Equal(furniture.sourceRect.Value with { X = 0, Y = 0 }, drawn[0].Source, $"Part of the texture of {name}");
        }
    }

    static IEnumerable<Wait> PaintPlacedObject(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var obj = PlaceObject(ctx, Furnace);
        var paintable = IPaintable.From(obj);
        ctx.Equal(TextureType.Craftable.WithName("Furnace"), paintable.ModelIdentifier, "Model of a furnace");
        ctx.Null(paintable.TextureIdentifier, "Texture of a fresh furnace");

        var model = ExampleTexture(paintable.ModelIdentifier, 1) ?? throw ctx.Skip("Example pack has no Furnace variation 1");
        paintable.ApplyTexture(model.UniqueIdentifierWithoutSeason);

        ctx.Equal(model.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, "Texture after painting");
        ctx.Equal(model, PatchTemplate.GetTextureForUse(paintable), "Texture the draw patches will use");
        yield return Wait.Draws(5);

        paintable.ApplyTexture(null);
        ctx.Null(paintable.TextureIdentifier, "Texture after clearing");
        ctx.False(obj.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME), "modData still has a texture name after clearing");
        yield return Wait.Draws(3);
    }

    static IEnumerable<Wait> BrokenModData(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        (string Name, string Variation)[] cases =
        [
            ("complete garbage", "banana"),
            ("Owner.NotAType_Furnace", "0"),
            ("Nobody.Installed.This.Craftable_Furnace", "3"),
            ($"{ExamplePackId}.Craftable_Furnace", "999"),
            ("", ""),
        ];

        foreach (var (name, variation) in cases)
        {
            var obj = PlaceObject(ctx, Furnace);
            obj.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER] = "whoever";
            obj.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = name;
            obj.modData[ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION] = variation;

            yield return Wait.Draws(3);
            ctx.Null(PatchTemplate.GetTextureForUse(IPaintable.From(obj)), $"Texture for ('{name}', '{variation}')");
        }
    }

    static IEnumerable<Wait> BuildingSkins(TestContext ctx)
    {
        var farm = Game1.getFarm();
        var building =
            farm.buildings.FirstOrDefault(b => b.GetData() is { Skins.Count: > 0 }) ?? throw ctx.Skip("No building with vanilla skins on the farm");
        var data = building.GetData();
        ctx.Note($"Using {building.buildingType.Value} at {building.tileX.Value},{building.tileY.Value}");

        var originalSkin = building.skinId.Value;
        var originalModData = new[] { ModDataKeys.ALTERNATIVE_TEXTURE_OWNER, ModDataKeys.ALTERNATIVE_TEXTURE_NAME, ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION }
            .Select(key => (key, value: building.modData.TryGetValue(key, out var value) ? value : null))
            .ToList();
        ctx.Defer(() =>
        {
            building.skinId.Value = originalSkin;
            foreach (var (key, value) in originalModData)
            {
                if (value is null)
                    building.modData.Remove(key);
                else
                    building.modData[key] = value;
            }
            building.resetTexture();
        });

        foreach (var wait in WarpTo(farm, new Point(building.tileX.Value + (building.tilesWide.Value / 2), building.tileY.Value + building.tilesHigh.Value + 1)))
            yield return wait;

        var paintable = IPaintable.From(building);
        var skin = data.Skins[0];

        paintable.ApplyTexture(new(skin.Id, paintable.ModelIdentifier, -1));
        ctx.Equal(skin.Id, building.skinId.Value, "skinId after choosing a vanilla skin");
        yield return Wait.Draws(3);

        paintable.ApplyTexture(TextureIdentifierWithoutSeason.DefaultFor(paintable.ModelIdentifier));
        ctx.Null(building.skinId.Value, "skinId after choosing 'Default'");
        ctx.Equal(AlternativeTextures.DEFAULT_OWNER, paintable.TextureIdentifier?.Owner, "Owner reported after choosing 'Default'");
        yield return Wait.Draws(3);

        if (ExampleTexture(paintable.ModelIdentifier, 0) is { } model)
        {
            paintable.ApplyTexture(model.UniqueIdentifierWithoutSeason);
            ctx.Equal(model.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, "Texture after applying an example texture");
            yield return Wait.Draws(5);
        }
        else
        {
            ctx.Note($"Example pack has no texture for {paintable.ModelIdentifier}, only checked vanilla skins");
        }
    }

    /// Draw patches used to flatten textures into new render targets every frame (stable, tractor garage).
    static IEnumerable<Wait> NoPerFrameTextures(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        /// Paint whatever we can find nearby, plus a furnace we place ourselves
        var obj = PlaceObject(ctx, Furnace);
        if (ExampleTexture(TextureType.Craftable.WithName("Furnace"), 0) is { } furnace)
            IPaintable.From(obj).ApplyTexture(furnace.UniqueIdentifierWithoutSeason);

        var farm = Game1.getFarm();
        if (farm.buildings.FirstOrDefault(b => b.buildingType.Value == "Stable") is { } stable)
        {
            var model = ExampleTexture(TextureType.Building.WithName("Stable"), 0);
            if (model is not null)
            {
                var paintable = IPaintable.From(stable);
                var original = paintable.TextureIdentifier;
                paintable.ApplyTexture(model.UniqueIdentifierWithoutSeason);
                ctx.Defer(() => paintable.ApplyTexture(original));
                ctx.Note("Painted the stable");

                foreach (var wait in WarpTo(farm, new Point(stable.tileX.Value + 2, stable.tileY.Value + stable.tilesHigh.Value + 1)))
                    yield return wait;
            }
        }
        else
        {
            ctx.Note("No stable on this farm, so the building cache isn't really exercised");
        }

        /// Let lazily created textures get created
        yield return Wait.Draws(10);

        using (new TextureCreationCounter())
        {
            yield return Wait.Draws(60);
            ctx.Note($"Created {TextureCreationCounter.RenderTargets} render targets, {TextureCreationCounter.Textures} textures over 60 frames");
            ctx.True(TextureCreationCounter.RenderTargets <= 1, $"{TextureCreationCounter.RenderTargets} render targets created in 60 frames");
            ctx.True(TextureCreationCounter.Textures <= 2, $"{TextureCreationCounter.Textures} textures created in 60 frames");
        }
    }
}
#endif
