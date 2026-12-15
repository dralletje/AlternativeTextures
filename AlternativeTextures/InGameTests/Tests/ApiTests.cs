#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// The API as another mod has it: their own copy of the interface, through SMAPI's proxy. So when this copy needs a
/// change to keep working, other mods break too.
public interface IOtherModsCopyOfTheApi
{
    IReadOnlyList<ISkin> GetSkins(object thing);
    string? GetSkin(object thing);
    bool SetSkin(object thing, string? skinId);
    ISkin? GetSkinById(string skinId);
    string? GetKind(object thing);

    public interface ISkin
    {
        string Id { get; }
        string PackId { get; }
        string? Name { get; }
        IReadOnlyList<string> Keywords { get; }
        IReadOnlyList<Season> Seasons { get; }
        Point SpriteSize { get; }
        Microsoft.Xna.Framework.Graphics.Texture2D? GetTexture(Season season);
        Microsoft.Xna.Framework.Graphics.Texture2D? GetPortrait(Season season);
    }
}

static class ApiTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Api: list, set, reset and forget the skin of a chest", Chest),
            new("Api: every kind of thing has skins", EveryKind),
            new("Api: skin of an animal follows it as it grows up", GrowingUp),
            new("Api: building gets a skin, and its normal look with Default", Building),
            new("Api: says which seasons a skin is for", Seasons),
            new("Api: wallpaper, floor and mailbox, as a WorldObject", NotObjects),
            new("Api: find a skin by its id, with its texture", ById),
        ];

    public static IOtherModsCopyOfTheApi Api(TestContext ctx) =>
        ctx.NotNull(ctx.Helper.ModRegistry.GetApi<IOtherModsCopyOfTheApi>(AlternativeTextures.MOD_ID), "API");

    static IEnumerable<Wait> Chest(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = Api(ctx);
        var chest = PlaceObject(ctx, "(BC)130");
        var expected = ctx.NotNull(ExampleTexture(TextureType.Craftable.WithName("Chest"), 1), "Second chest of the example pack");

        var skins = api.GetSkins(chest).Where(x => x.PackId == ExamplePackId).ToList();
        ctx.Equal(2, skins.Count, "Chests in the example pack");
        ctx.True(skins[1].Keywords.Contains(ExamplePackId), "Keywords come through");
        ctx.Null(api.GetSkin(chest), "Skin of a new chest");

        ctx.True(api.SetSkin(chest, skins[1].Id), "Setting a skin works");
        ctx.Equal(skins[1].Id, api.GetSkin(chest), "Skin after setting it");
        ctx.Equal(expected, PatchTemplate.GetTextureForUse(IPaintable.From(chest)), "What gets drawn");
        yield return Wait.Draws(3);

        ctx.False(api.SetSkin(chest, "Someone.Craftable_Chest_0"), "Setting a skin that doesn't exist");
        ctx.Equal(skins[1].Id, api.GetSkin(chest), "Skin after trying one that doesn't exist");

        ctx.True(api.SetSkin(chest, "Default"), "Setting Default works");
        ctx.Equal("Default", api.GetSkin(chest), "Skin after Default");
        ctx.Null(PatchTemplate.GetTextureForUse(IPaintable.From(chest)), "What gets drawn for Default");

        ctx.True(api.SetSkin(chest, null), "Forgetting works");
        ctx.Null(api.GetSkin(chest), "Skin after forgetting");
    }

    static IEnumerable<Wait> EveryKind(TestContext ctx)
    {
        var api = Api(ctx);
        foreach (
            var thing in new object[]
            {
                Furniture.GetFurnitureInstance("0"),
                new Fence(default, "323", false),
                new Flooring("0"),
                new Tree("1", 5),
                new Grass(Grass.springGrass, 4),
                new HoeDirt(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) },
                new ResourceClump(ResourceClump.stumpIndex, 2, 2, default),
                new GiantCrop("Melon", default),
                new GreenSlime(Vector2.Zero),
            }
        )
        {
            var skins = api.GetSkins(thing);
            ctx.True(skins.Count > 0, $"{thing.GetType().Name} has skins");
            /// The example pack has one of those for the poppy
            ctx.False(skins.Any(skin => skin.Id.EndsWith("_-1")), $"{thing.GetType().Name} has the game's own look as a skin");
            ctx.True(api.SetSkin(thing, skins[^1].Id), $"{thing.GetType().Name} takes a skin");
            ctx.Equal(skins[^1].Id, api.GetSkin(thing), $"Skin of {thing.GetType().Name}");
        }
        ctx.Equal(0, api.GetSkins(new HoeDirt()).Count, "Skins of dirt without a crop");
        ctx.False(api.SetSkin(new HoeDirt(), "Default"), "Dirt without a crop takes a skin");
        yield break;
    }

    static IEnumerable<Wait> GrowingUp(TestContext ctx)
    {
        var api = Api(ctx);
        var chicken = new FarmAnimal("White Chicken", Game1.Multiplayer.getNewID(), Game1.player.UniqueMultiplayerID);
        api.SetSkin(chicken, api.GetSkins(chicken).First(x => x.PackId == ExamplePackId).Id);
        ctx.Equal($"{ExamplePackId}.Character_BabyWhite Chicken_0", api.GetSkin(chicken), "Skin of the chick");
        chicken.growFully();
        ctx.Equal($"{ExamplePackId}.Character_White Chicken_0", api.GetSkin(chicken), "Skin of the chicken");
        ctx.True(api.GetSkins(chicken).Any(x => x.Id == api.GetSkin(chicken)), "It's one of the chicken's skins");
        yield break;
    }

    static IEnumerable<Wait> Building(TestContext ctx)
    {
        RequirePack(ctx);
        var api = Api(ctx);
        var coop = FarmBuilding(ctx, "Coop");
        api.SetSkin(coop, null);
        ctx.Null(api.GetSkin(coop), "Skin of a normal coop");
        var skin = api.GetSkins(coop)[0];
        ctx.True(api.SetSkin(coop, skin.Id), "Setting a skin works");
        ctx.Equal(skin.Id, api.GetSkin(coop), "Skin after setting it");
        ctx.True(api.SetSkin(coop, "Default"), "Setting Default works");
        ctx.Equal("Default", api.GetSkin(coop), "Skin after Default");
        ctx.True(api.SetSkin(coop, null), "Forgetting works");
        ctx.Null(api.GetSkin(coop), "Skin after forgetting");

        /// A skin of the game itself, as Robin gives it
        var cabin = FarmBuilding(ctx, "Cabin");
        api.SetSkin(cabin, null);
        cabin.skinId.Value = "Log Cabin";
        ctx.Equal("Default", api.GetSkin(cabin), "Skin of a log cabin");
        yield break;
    }

    static IEnumerable<Wait> NotObjects(TestContext ctx)
    {
        var api = Api(ctx);
        var home = Utility.getHomeOfFarmer(Game1.player);
        WorldObject[] things =
        [
            new WorldObject.Wallpaper(home, home.appliedWallpaper.Keys.First()),
            new WorldObject.Floor(home, home.appliedFloor.Keys.First()),
            new WorldObject.Mailbox(Game1.getFarm()),
        ];
        foreach (var thing in things)
        {
            var original = api.GetSkin(thing);
            ctx.Defer(() => api.SetSkin(thing, original));
            var skin = api.GetSkins(thing)[0];
            ctx.True(api.SetSkin(thing, skin.Id), $"{thing} takes a skin");
            ctx.Equal(skin.Id, api.GetSkin(thing), $"Skin of {thing}");
            ctx.True(api.SetSkin(thing, "Default"), $"{thing} takes Default");
            ctx.Equal("Default", api.GetSkin(thing), $"Skin of {thing} after Default");
        }
        ctx.Equal("Decoration_Wallpaper", api.GetKind(things[0]), "Kind of wallpaper");

        var chest = new Chest(true, "130");
        ctx.Equal(api.GetKind(chest), api.GetKind(new WorldObject.Object(chest)), "Kind of a chest, as itself and as a WorldObject");
        ctx.Null(api.GetKind(new HoeDirt()), "Kind of dirt without a crop");
        yield break;
    }

    static IEnumerable<Wait> ById(TestContext ctx)
    {
        var api = Api(ctx);
        var fence = api.GetSkins(new Fence(default, "322", false)).Where(x => x.PackId == ExamplePackId).ToList()[2];
        var found = ctx.NotNull(api.GetSkinById(fence.Id), "The third wood fence");
        ctx.Equal(fence.Id, found.Id, "Its id");
        ctx.True(fence.Seasons.SequenceEqual(found.Seasons), "It has the same seasons");
        var texture = ctx.NotNull(found.GetTexture(Season.Summer), "Its texture in summer");
        ctx.True(ReferenceEquals(texture, fence.GetTexture(Season.Summer)), "It's the same texture each time");
        ctx.True(found.SpriteSize.X > 0 && found.SpriteSize.X <= texture.Width && found.SpriteSize.Y <= texture.Height, $"Sprite size {found.SpriteSize} fits the texture");
        ctx.Null(found.GetTexture(Season.Spring), "Its texture in spring");
        ctx.Null(api.GetSkinById("Someone.Craftable_Chest_0"), "A skin that doesn't exist");

        ctx.Null(found.GetPortrait(Season.Summer), "The portrait of a fence");
        var raincoats = api.GetSkins(CreateVillager()).Where(x => x.PackId == VillagerPackId).ToList();
        ctx.Equal(2, raincoats.Select(x => ctx.NotNull(x.GetPortrait(Season.Summer), $"Portrait of {x.Name}").Name).Distinct().Count(), "Different portraits");
        yield break;
    }

    static IEnumerable<Wait> Seasons(TestContext ctx)
    {
        /// The example pack has two for spring, and three for all seasons that the ones for spring replace
        var skins = Api(ctx).GetSkins(new Fence(default, "322", false)).Where(x => x.PackId == ExamplePackId).ToList();
        ctx.Equal(3, skins.Count, "Wood fences");
        ctx.Equal("Spring, Summer, Fall, Winter", string.Join(", ", skins[0].Seasons), "Seasons of the first");
        ctx.Equal("Summer, Fall, Winter", string.Join(", ", skins[2].Seasons), "Seasons of the third");
        yield break;
    }
}
#endif
