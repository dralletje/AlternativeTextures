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
    IReadOnlyList<ISkin> GetSkins(WorldObject thing);
    string? GetSkin(WorldObject thing);
    bool SetSkin(WorldObject thing, string? skinId, OtherModsCopyOfPriority priority = OtherModsCopyOfPriority.Automatic);
    bool SetLocalSkin(WorldObject thing, string? skinId);
    ISkin? GetSkinById(string skinId);
    string? GetKind(WorldObject thing);

    public interface ISkin
    {
        string Id { get; }
        string PackId { get; }
        string? Name { get; }
        IReadOnlyList<string> Keywords { get; }
        IReadOnlyList<Season> Seasons { get; }
        Point SpriteSize { get; }
        Microsoft.Xna.Framework.Graphics.Texture2D? GetTexture(Season season);
        Microsoft.Xna.Framework.Graphics.Texture2D? GetCurrentTexture(WorldObject thing, Season season);
        bool IsAnimated { get; }
        Microsoft.Xna.Framework.Graphics.Texture2D? GetPortrait(Season season);
    }
}

public enum OtherModsCopyOfPriority
{
    Automatic = 0,
    Player = 100,
}

static class ApiTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Api: list, set, reset and forget the skin of a chest", Chest),
            new("Api: every kind of thing has skins", EveryKind),
            new("Api: every resource clump takes a skin, also one from another mod", Clumps),
            new("Api: skin of an animal follows it as it grows up", GrowingUp),
            new("Api: building gets a skin, and its normal look with Default", Building),
            new("Api: says which seasons a skin is for", Seasons),
            new("Api: wallpaper, floor and mailbox, as a WorldObject", NotObjects),
            new("Api: find a skin by its id, with its texture", ById),
            new("Choices: what the player chose goes first, then the mod that chose last", WhoGoesFirst),
            new("Choices: those of a removed mod don't count, until it's back", RemovedMod),
            new("Choices: a skin from before them is the player's", FromBefore),
            new("Local: skin that only this player sees, on everything that can have one", LocalSkin),
            new("Local: gets drawn, and the mailbox gets its normal look back", LocalSkinDrawn),
            new("Choices: on dirt, they're about the crop that's there now", CropChoices),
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
            var thing in new WorldObject[]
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
            ctx.True(api.SetSkin(thing, skins[^1].Id, OtherModsCopyOfPriority.Player), $"{thing.GetType().Name} takes a skin");
            ctx.Equal(skins[^1].Id, api.GetSkin(thing), $"Skin of {thing.GetType().Name}");
        }
        ctx.Equal(0, api.GetSkins(new HoeDirt()).Count, "Skins of dirt without a crop");
        ctx.False(api.SetSkin(new HoeDirt(), "Default"), "Dirt without a crop takes a skin");
        var springOnion = new HoeDirt(0, Game1.getFarm()) { crop = new Crop(true, "1", 1, 1, Game1.getFarm()) };
        ctx.Equal(0, api.GetSkins(springOnion).Count, "Skins of a spring onion, which has no seed");
        yield break;
    }

    static IEnumerable<Wait> Clumps(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = Api(ctx);
        var location = Game1.currentLocation;
        (int Index, string? Sheet)[] kinds =
        [
            (ResourceClump.stumpIndex, null),
            (ResourceClump.mineRock1Index, null),
            (ResourceClump.mineRock2Index, null),
            (ResourceClump.mineRock3Index, null),
            (ResourceClump.mineRock4Index, null),
            (ResourceClump.quarryBoulderIndex, "TileSheets\\Objects_2"),
            (ResourceClump.greenRainBush1Index, "TileSheets\\Objects_2"),
            (ResourceClump.greenRainBush2Index, "TileSheets\\Objects_2"),
            (20, "TileSheets\\Objects_2"),
        ];
        /// In rows of three around the player, to see in the recording
        var clumps = kinds
            .Select((kind, i) => new ResourceClump(kind.Index, 2, 2, Game1.player.Tile + new Vector2((i % 3 * 3) - 4, (i / 3 * 3) + 1), textureName: kind.Sheet))
            .ToList();
        foreach (var clump in clumps)
        {
            location.resourceClumps.Add(clump);
            ctx.Defer(() => location.resourceClumps.Remove(clump));
        }
        yield return Wait.Draws(90);

        foreach (var clump in clumps)
        {
            var skins = api.GetSkins(clump);
            ctx.Equal(2, skins.Count, $"Skins for {api.GetKind(clump)}");
            ctx.True(api.SetSkin(clump, skins[1].Id), $"{api.GetKind(clump)} takes a skin");
            ctx.Equal(skins[1].Id, api.GetSkin(clump), $"Skin of {api.GetKind(clump)}");
        }
        ctx.Equal(kinds.Length, clumps.Select(clump => api.GetKind(clump)).Distinct().Count(), "Kinds");
        yield return Wait.Draws(90);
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
        api.SetSkin(coop, null, OtherModsCopyOfPriority.Player);
        ctx.Null(api.GetSkin(coop), "Skin of a normal coop");
        var skin = api.GetSkins(coop)[0];
        ctx.True(api.SetSkin(coop, skin.Id, OtherModsCopyOfPriority.Player), "Setting a skin works");
        ctx.Equal(skin.Id, api.GetSkin(coop), "Skin after setting it");
        ctx.True(api.SetSkin(coop, "Default", OtherModsCopyOfPriority.Player), "Setting Default works");
        ctx.Equal("Default", api.GetSkin(coop), "Skin after Default");
        ctx.True(api.SetSkin(coop, null, OtherModsCopyOfPriority.Player), "Forgetting works");
        ctx.Null(api.GetSkin(coop), "Skin after forgetting");

        /// A skin of the game itself, as Robin gives it
        var cabin = FarmBuilding(ctx, "Cabin");
        api.SetSkin(cabin, null, OtherModsCopyOfPriority.Player);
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
            ctx.Defer(() => api.SetSkin(thing, original, OtherModsCopyOfPriority.Player));
            var skin = api.GetSkins(thing)[0];
            ctx.True(api.SetSkin(thing, skin.Id, OtherModsCopyOfPriority.Player), $"{thing} takes a skin");
            ctx.Equal(skin.Id, api.GetSkin(thing), $"Skin of {thing}");
            ctx.True(api.SetSkin(thing, "Default", OtherModsCopyOfPriority.Player), $"{thing} takes Default");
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
        ctx.False(found.IsAnimated, "It doesn't move");
        ctx.True(ReferenceEquals(texture, found.GetCurrentTexture(new Fence(default, "322", false), Season.Summer)), "Then its current texture is the same one");

        var cask = new Cask(default);
        var moving = ctx.NotNull(api.GetSkins(cask).FirstOrDefault(skin => skin.IsAnimated), "Animated skin of a cask");
        ctx.Equal(new Point(96, 32), ctx.NotNull(moving.GetTexture(Game1.season), "Its image").Bounds.Size, "Size of its image");
        ctx.Equal(new Point(16, 32), ctx.NotNull(moving.GetCurrentTexture(cask, Game1.season), "Its frame").Bounds.Size, "Size of its frame");
        ctx.Null(api.GetSkinById("Someone.Craftable_Chest_0"), "A skin that doesn't exist");

        ctx.Null(found.GetPortrait(Season.Summer), "The portrait of a fence");
        var outfits = api.GetSkins(CreateVillager()).Where(x => x.PackId == VillagerPackId).ToList();
        ctx.Equal(3, outfits.Select(x => ctx.NotNull(x.GetPortrait(Season.Summer), $"Portrait of {x.Name}").Name).Distinct().Count(), "Different portraits");
        yield break;
    }

    const string PaintTools = "dralletje.AlternativeTexturesPaintTools";

    static IEnumerable<Wait> WhoGoesFirst(TestContext ctx)
    {
        var chest = new Chest(true, "130");
        var (one, other) = (Api(ctx), new AlternativeTexturesApi(PaintTools));
        var (first, second) = (one.GetSkins(chest)[0].Id, one.GetSkins(chest)[1].Id);

        one.SetSkin(chest, first);
        other.SetSkin(chest, second);
        ctx.Equal(second, one.GetSkin(chest), "The mod that chose last");

        /// The same one as it has already: that's a choice too
        one.SetSkin(chest, second, OtherModsCopyOfPriority.Player);
        other.SetSkin(chest, first);
        ctx.Equal(second, one.GetSkin(chest), "With a choice of the player");
        one.SetSkin(chest, "Default", OtherModsCopyOfPriority.Player);
        ctx.Equal("Default", one.GetSkin(chest), "When the player chose the normal look");

        one.SetSkin(chest, null, OtherModsCopyOfPriority.Player);
        ctx.Equal(first, one.GetSkin(chest), "Without the choice of the player");
        other.SetSkin(chest, null);
        one.SetSkin(chest, null);
        ctx.Null(one.GetSkin(chest), "Without any");
        ctx.Equal(0, chest.modData.Count(), "Nothing is left on the chest");
        yield break;
    }

    static IEnumerable<Wait> RemovedMod(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var removed = new AlternativeTexturesApi("Someone.Removed");
        var api = Api(ctx);
        var inside = new Chest(true, "130");
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(0, 3));
        var chest = new Chest(true, tile);
        location.objects.Add(tile, chest);
        ctx.Defer(() => location.objects.Remove(tile));
        chest.Items.Add(inside);
        var chicken = PlaceCreature(ctx, CreateAnimal("White Chicken"));
        var coop = FarmBuilding(ctx, "Coop");
        ctx.Defer(() => removed.SetSkin(coop, null));
        api.SetSkin(coop, null, OtherModsCopyOfPriority.Player);

        WorldObject[] things = [chest, inside, chicken, coop];
        foreach (var thing in things)
            removed.SetSkin(thing, api.GetSkins(thing)[0].Id);
        var under = api.GetSkins(chest)[1].Id;
        api.SetSkin(chest, under);
        removed.SetSkin(chest, api.GetSkins(chest)[0].Id);

        Choices.ShowWhatCountsEverywhere();
        ctx.Equal(under, api.GetSkin(chest), "The chest, which another mod also chose for");
        foreach (var thing in things[1..])
            ctx.Null(api.GetSkin(thing), $"Skin of the {thing.GetType().Name}");

        SetOption(ctx, () => Choices.IsModLoaded, value => Choices.IsModLoaded = value, _ => true);
        Choices.ShowWhatCountsEverywhere();
        foreach (var thing in things)
            ctx.Equal(api.GetSkins(thing)[0].Id, api.GetSkin(thing), $"Skin of the {thing.GetType().Name} when it's back");
    }

    static IEnumerable<Wait> FromBefore(TestContext ctx)
    {
        var api = Api(ctx);
        var chest = new Chest(true, "130");
        var (first, second) = (api.GetSkins(chest)[0].Id, api.GetSkins(chest)[1].Id);
        IPaintable.From(chest).ApplyTexture(ctx.NotNull(ExampleTexture(TextureType.Craftable.WithName("Chest"), 1), "Chest").UniqueIdentifierWithoutSeason);
        var old = ctx.NotNull(api.GetSkin(chest), "Skin");
        new AlternativeTexturesApi(PaintTools).SetSkin(chest, first == old ? second : first);
        ctx.Equal(old, api.GetSkin(chest), "After a mod chose another");
        api.SetSkin(chest, null, OtherModsCopyOfPriority.Player);
        ctx.Equal(first == old ? second : first, api.GetSkin(chest), "After the player takes it back");
        yield break;
    }

    static IEnumerable<Wait> LocalSkin(TestContext ctx)
    {
        var api = Api(ctx);
        var dirt = new HoeDirt(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) };
        var coop = FarmBuilding(ctx, "Coop");
        ctx.Defer(() => api.SetSkin(coop, null, OtherModsCopyOfPriority.Player));
        ctx.Defer(() => api.SetLocalSkin(coop, null));
        (WorldObject Thing, StardewValley.Mods.ModDataDictionary ModData)[] things =
        [
            (coop, coop.modData),
            (dirt, dirt.modData),
            .. new StardewValley.Object[] { new Chest(true, "130"), new Fence(default, "322", false), Furniture.GetFurnitureInstance("0") }.Select(x => ((WorldObject)x, x.modData)),
            .. new TerrainFeature[] { new Tree("1", 5), new Grass(Grass.springGrass, 4), new Flooring("0") }.Select(x => ((WorldObject)x, x.modData)),
            .. new Character[] { CreateVillager(), CreateAnimal("White Chicken"), new StardewValley.Characters.Pet(0, 0, "0", "Cat") }.Select(x => ((WorldObject)x, x.modData)),
        ];
        foreach (var (thing, modData) in things)
        {
            string Saved() => string.Join(", ", modData.Pairs.Select(pair => $"{pair.Key}={pair.Value}").OrderBy(x => x));
            var skins = api.GetSkins(thing);
            var (shared, local) = (skins[0].Id, skins[^1].Id);
            ctx.False(shared == local, $"{thing} has several skins");
            api.SetSkin(thing, shared, OtherModsCopyOfPriority.Player);
            var saved = Saved();

            ctx.True(api.SetLocalSkin(thing, local), $"{thing} takes a local skin");
            ctx.Equal(local, api.GetSkin(thing), $"Local skin of {thing}");
            ctx.Equal(saved, Saved(), $"What's saved and shared of {thing}");

            /// Like another player painting it
            api.SetSkin(thing, "Default", OtherModsCopyOfPriority.Player);
            ctx.Equal(local, api.GetSkin(thing), $"Local skin of {thing} after someone else painted it");
            api.SetLocalSkin(thing, "Default");
            api.SetSkin(thing, shared, OtherModsCopyOfPriority.Player);
            ctx.Equal("Default", api.GetSkin(thing), $"{thing} with the normal look, only here");
            api.SetLocalSkin(thing, null);
            ctx.Equal(shared, api.GetSkin(thing), $"{thing} without a local skin");
        }

        var home = Utility.getHomeOfFarmer(Game1.player);
        var wallpaper = new WorldObject.Wallpaper(home, home.appliedWallpaper.Keys.First());
        ctx.False(api.SetLocalSkin(wallpaper, api.GetSkins(wallpaper)[0].Id), "Wallpaper takes a local skin");
        yield break;
    }

    static IEnumerable<Wait> LocalSkinDrawn(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var api = Api(ctx);
        var coop = FarmBuilding(ctx, "Coop");
        var mailbox = new WorldObject.Mailbox(Game1.getFarm());
        var chicken = PlaceCreature(ctx, CreateAnimal("White Chicken"));
        var tree = new Tree("1", 5) { Location = Game1.currentLocation };
        var chest = PlaceObject(ctx, "(BC)130");
        ctx.Defer(() => api.SetLocalSkin(coop, null));
        ctx.Defer(() => api.SetLocalSkin(mailbox, null));
        string MailboxTexture() =>
            Game1.getFarm().buildings.First(building => building.buildingType.Value == "Farmhouse").GetData().DrawLayers.First(layer => layer.Id == "Default_Mailbox").Texture;

        yield return Wait.Draws(5);
        var (normalCoop, normalChicken, normalTree) = (coop.texture.Value, chicken.Sprite.Texture, tree.texture.Value);
        foreach (var thing in (WorldObject[])[coop, mailbox, chicken, tree, chest])
            ctx.True(api.SetLocalSkin(thing, api.GetSkins(thing)[0].Id), $"{thing} takes a local skin");
        yield return Wait.Draws(60);
        ctx.False(ReferenceEquals(normalCoop, coop.texture.Value), "The coop still has its normal texture");
        ctx.Equal(api.GetSkins(chicken)[0].GetTexture(Game1.season)!.Name, chicken.Sprite.Texture.Name, "Texture of the chicken");
        ctx.False(ReferenceEquals(normalTree, tree.texture.Value), "The tree still has its normal texture");
        ctx.False(MailboxTexture() == "Buildings\\Mailbox", "The mailbox still has its normal texture");

        foreach (var thing in (WorldObject[])[coop, mailbox, chicken, tree, chest])
            api.SetLocalSkin(thing, null);
        yield return Wait.Draws(5);
        ctx.Equal(normalCoop.Name, coop.texture.Value.Name, "Texture of the coop without it");
        ctx.Equal(normalChicken.Name, chicken.Sprite.Texture.Name, "Texture of the chicken without it");
        ctx.Equal(normalTree.Name, tree.texture.Value.Name, "Texture of the tree without it");
        ctx.Equal("Buildings\\Mailbox", MailboxTexture(), "Texture of the mailbox without it");

        /// The farmhouse has no skin itself
        ctx.Defer(() => api.SetSkin(mailbox, null));
        ctx.True(api.SetSkin(mailbox, api.GetSkins(mailbox)[0].Id), "The mailbox takes a skin that everyone sees");
        yield return Wait.Draws(5);
        ctx.False(MailboxTexture() == "Buildings\\Mailbox", "The mailbox still has its normal texture, with a skin that everyone sees");
    }

    static IEnumerable<Wait> CropChoices(TestContext ctx)
    {
        var api = Api(ctx);
        var dirt = new HoeDirt(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) };
        var skin = api.GetSkins(dirt)[0].Id;
        api.SetSkin(dirt, skin, OtherModsCopyOfPriority.Player);
        dirt.crop = new Crop("472", 1, 1, Game1.getFarm());
        ctx.Null(api.GetSkin(dirt), "Skin of the next crop");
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
