#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using Dral.Stardew;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;
using static AlternativeTextures.InGameTests.TwoPlayers;

namespace AlternativeTextures.InGameTests.Tests;

/// What the host asks the guest. The host calls these itself as well, to compare.
/// A thing is named by where it is, because both games have their own objects for it: see Find.
public static class GuestSide
{
    public static string IsReady() => (Context.IsWorldReady && Context.IsPlayerFree).ToString();

    public static string Location() => Game1.currentLocation?.NameOrUniqueName ?? "on the way";

    public static string? Warp(string location, string x, string y)
    {
        Game1.warpFarmer(location, int.Parse(x), int.Parse(y), false);
        return null;
    }

    public static string Exceptions() => string.Join("; ", TestRunner.TakeModExceptions());

    public static string IsModLoaded(string id) => Choices.IsModLoaded(id).ToString();

    public static string? Skin(string thing) => Find(thing) is { } found ? new AlternativeTexturesApi("Test").GetSkin(found) : "not there";

    public static string SetSkin(string thing, string mod, string skin, string priority) =>
        new AlternativeTexturesApi(mod).SetSkin(Find(thing)!, skin == "" ? null : skin, Enum.Parse<SkinPriority>(priority)).ToString();

    public static string SetLocalSkin(string thing, string skin) => new AlternativeTexturesApi("Test").SetLocalSkin(Find(thing)!, skin == "" ? null : skin).ToString();

    /// What's in the texture it's drawn with, for what keeps one. Textures of painted buildings have no name.
    public static string Texture(string thing)
    {
        if (
            Find(thing) switch
            {
                WorldObject.Building(var building) => building.texture.Value,
                WorldObject.TerrainFeature(Tree tree) => tree.texture.Value,
                WorldObject.Creature(var creature) => creature.Sprite.Texture,
                WorldObject.Mailbox(var farm) => Game1.content.Load<Texture2D>(
                    farm.buildings.First(building => building.buildingType.Value == "Farmhouse").GetData().DrawLayers.First(layer => layer.Id == "Default_Mailbox").Texture
                ),
                _ => null,
            }
            is not { } texture
        )
            return "none";
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        uint sum = 17;
        foreach (var pixel in pixels)
            sum = unchecked((sum * 31) + pixel.PackedValue);
        return $"{texture.Width}x{texture.Height} {sum}";
    }

    public static WorldObject? Find(string thing)
    {
        var parts = thing.Split(' ');
        Vector2 Tile() => new(int.Parse(parts[2]), int.Parse(parts[3]));
        GameLocation Place() => Game1.getLocationFromName(parts[1]);
        return parts[0] switch
        {
            "building" => Game1.getFarm().buildings.First(building => building.buildingType.Value == parts[1]),
            "mailbox" => new WorldObject.Mailbox(Game1.getFarm()),
            "villager" => Game1.getCharacterFromName(parts[1]),
            "animal" => Game1.getFarm().animals.TryGetValue(long.Parse(parts[1]), out var animal) ? animal : (WorldObject?)null,
            "feature" => Place().terrainFeatures.TryGetValue(Tile(), out var feature) ? feature : (WorldObject?)null,
            "object" => Place().objects.TryGetValue(Tile(), out var placed) ? placed : (WorldObject?)null,
            _ => throw new ArgumentException(thing),
        };
    }
}

/// With a second game that joined this one, see TwoPlayers
static class MultiplayerTests
{
    const string Automatic = nameof(SkinPriority.Automatic);
    const string Player = nameof(SkinPriority.Player);
    const string PaintTools = "dralletje.AlternativeTexturesPaintTools";

    public static IEnumerable<InGameTest> Get() =>
        new InGameTest[]
        {
            new("Two players: the guest sees what the host paints", HostPaints),
            new("Two players: the host sees what the guest paints", GuestPaints),
            new("Two players: a local skin is only there for who set it", LocalSkins),
            new("Two players: when both choose at once, they see the same, and no choice is lost", AtOnce),
            new("Two players: the guest sees skins in a place they enter later", EnterLater),
            new("Two players: a mod counts when one of them has it", WhoseMods),
        }.Select(test => test with { Body = ctx => WithGuest(ctx, test.Body) });

    static IEnumerable<Wait> WithGuest(TestContext ctx, Func<TestContext, IEnumerable<Wait>> body)
    {
        yield return Wait.Until(() => ctx.Helper.Multiplayer.GetConnectedPlayers().Any(player => player.HasSmapi), "the guest to join", 60 * 50);
        foreach (var wait in GuestGets(ctx, "True", "Ready", nameof(GuestSide.IsReady)))
            yield return wait;
        foreach (var wait in WarpToFarm())
            yield return wait;
        foreach (var wait in WarpGuest(ctx, "Farm", Game1.player.TilePoint + new Point(1, 0)))
            yield return wait;
        foreach (var wait in body(ctx))
            yield return wait;
        foreach (var wait in GuestGets(ctx, "", "Exceptions", nameof(GuestSide.Exceptions)))
            yield return wait;
    }

    static IEnumerable<Wait> WarpGuest(TestContext ctx, string location, Point tile) =>
        Tell(nameof(GuestSide.Warp), location, tile.X.ToString(), tile.Y.ToString())
            .Concat(GuestGets(ctx, location, "Location", nameof(GuestSide.Location)))
            .Concat(GuestGets(ctx, "True", "Ready", nameof(GuestSide.IsReady)));

    /// One of every kind that keeps its texture, and one that doesn't. They're gone again after the test.
    static List<string> Things(TestContext ctx)
    {
        var farm = Game1.getFarm();
        var treeTile = FindFreeTile(ctx, farm, Game1.player.Tile + new Vector2(0, 5));
        farm.terrainFeatures.Add(treeTile, new Tree("1", 5));
        ctx.Defer(() => farm.terrainFeatures.Remove(treeTile));
        var chest = PlaceObject(ctx, "(BC)130");
        var chicken = (FarmAnimal)PlaceCreature(ctx, CreateAnimal("White Chicken"));
        List<string> things =
        [
            "building Coop",
            "mailbox",
            $"feature Farm {treeTile.X} {treeTile.Y}",
            $"animal {chicken.myID.Value}",
            $"object Farm {chest.TileLocation.X} {chest.TileLocation.Y}",
        ];
        foreach (var thing in things.Take(2))
            foreach (var mod in new[] { AlternativeTextures.MOD_ID, PaintTools })
                ctx.Defer(() => GuestSide.SetSkin(thing, mod, "", Player));
        return things;
    }

    static string[] SkinsOf(string thing) => [.. new AlternativeTexturesApi("Test").GetSkins(GuestSide.Find(thing)!).Select(skin => skin.Id)];

    static bool KeepsTexture(string thing) => !thing.StartsWith("object");

    /// Both see this skin, and draw it
    static IEnumerable<Wait> BothSee(TestContext ctx, string? skin, string thing)
    {
        foreach (var wait in HostGets(ctx, skin, $"Skin of {thing}", () => GuestSide.Skin(thing)))
            yield return wait;
        foreach (var wait in GuestGets(ctx, skin, $"Skin of {thing}", nameof(GuestSide.Skin), thing))
            yield return wait;
        if (!KeepsTexture(thing))
            yield break;
        string? ofGuest = null;
        for (var tries = 0; tries < 60; tries++)
        {
            yield return Wait.Draws(2);
            foreach (var wait in Ask(answer => ofGuest = answer, nameof(GuestSide.Texture), thing))
                yield return wait;
            if (ofGuest == GuestSide.Texture(thing))
                break;
        }
        ctx.Equal(GuestSide.Texture(thing), ofGuest, $"Texture of {thing} with {skin ?? "no skin"}, for the guest");
    }

    static IEnumerable<Wait> HostPaints(TestContext ctx) =>
        Things(ctx)
            .SelectMany(thing =>
                new[] { SkinsOf(thing)[0], SkinsOf(thing)[^1], null }.SelectMany(skin =>
                {
                    GuestSide.SetSkin(thing, PaintTools, skin ?? "", Player);
                    return BothSee(ctx, skin, thing);
                })
            );

    static IEnumerable<Wait> GuestPaints(TestContext ctx) =>
        Things(ctx)
            .SelectMany(thing =>
                GuestGets(ctx, GuestSide.Skin(thing), $"Skin of {thing}", nameof(GuestSide.Skin), thing)
                    .Concat(
                        new[] { SkinsOf(thing)[0], SkinsOf(thing)[^1], null }.SelectMany(skin =>
                            Tell(nameof(GuestSide.SetSkin), thing, PaintTools, skin ?? "", Player).Concat(BothSee(ctx, skin, thing))
                        )
                    )
            );

    static IEnumerable<Wait> LocalSkins(TestContext ctx)
    {
        foreach (var thing in Things(ctx))
        {
            var (local, shared) = (SkinsOf(thing)[^1], SkinsOf(thing)[0]);
            var before = GuestSide.Skin(thing);
            foreach (var wait in GuestGets(ctx, before, $"Skin of {thing}", nameof(GuestSide.Skin), thing))
                yield return wait;

            foreach (var wait in Tell(nameof(GuestSide.SetLocalSkin), thing, local))
                yield return wait;
            yield return Wait.Draws(5);
            string? texture = null;
            if (KeepsTexture(thing))
                foreach (var wait in Ask(answer => texture = answer, nameof(GuestSide.Texture), thing))
                    yield return wait;
            yield return Wait.Ticks(60);
            ctx.Equal(before, GuestSide.Skin(thing), $"Skin of {thing} for the host, when the guest has a local one");

            /// Time for it to arrive, because nothing should change when it does
            GuestSide.SetSkin(thing, PaintTools, shared, Player);
            yield return Wait.Ticks(90);
            foreach (var wait in GuestGets(ctx, local, $"Skin of {thing} after the host painted it", nameof(GuestSide.Skin), thing))
                yield return wait;
            if (KeepsTexture(thing))
                foreach (var wait in GuestGets(ctx, texture, $"Texture of {thing} after the host painted it", nameof(GuestSide.Texture), thing))
                    yield return wait;

            foreach (var wait in Tell(nameof(GuestSide.SetLocalSkin), thing, ""))
                yield return wait;
            foreach (var wait in BothSee(ctx, shared, thing))
                yield return wait;
        }
    }

    /// With different mods, in both orders
    static IEnumerable<Wait> AtOnce(TestContext ctx)
    {
        var thing = Things(ctx)[^1];
        foreach (var wait in GuestGets(ctx, null, "Skin before", nameof(GuestSide.Skin), thing))
            yield return wait;
        var (ofHost, ofGuest) = (SkinsOf(thing)[0], SkinsOf(thing)[^1]);

        for (var round = 0; round < 6; round++)
        {
            var hostIsPlayer = round % 2 == 0;
            /// Ask first, and choose at about the moment that arrives there: so neither knows of the other's
            var asking = Tell(nameof(GuestSide.SetSkin), thing, PaintTools, ofGuest, hostIsPlayer ? Automatic : Player).GetEnumerator();
            asking.MoveNext();
            yield return Wait.Ticks(round / 2);
            GuestSide.SetSkin(thing, AlternativeTextures.MOD_ID, ofHost, hostIsPlayer ? Player : Automatic);
            yield return asking.Current;
            while (asking.MoveNext())
                yield return asking.Current;
            yield return Wait.Ticks(60);

            foreach (var wait in BothSee(ctx, hostIsPlayer ? ofHost : ofGuest, thing))
                yield return wait;

            /// Without what's shown, the other's choice is there
            GuestSide.SetSkin(thing, hostIsPlayer ? AlternativeTextures.MOD_ID : PaintTools, "", Player);
            foreach (var wait in BothSee(ctx, hostIsPlayer ? ofGuest : ofHost, thing))
                yield return wait;
            GuestSide.SetSkin(thing, hostIsPlayer ? PaintTools : AlternativeTextures.MOD_ID, "", Player);
            foreach (var wait in BothSee(ctx, null, thing))
                yield return wait;
        }
    }

    static IEnumerable<Wait> EnterLater(TestContext ctx)
    {
        /// The guest only gets what's in here when they enter
        var town = Game1.getLocationFromName("Backwoods");
        var tile = FindFreeTile(ctx, town, new Vector2(22, 24));
        var chest = new Chest(true, tile);
        town.objects.Add(tile, chest);
        ctx.Defer(() => town.objects.Remove(tile));
        var treeTile = FindFreeTile(ctx, town, tile);
        town.terrainFeatures.Add(treeTile, new Tree("1", 5));
        ctx.Defer(() => town.terrainFeatures.Remove(treeTile));
        string[] things = [$"object Backwoods {tile.X} {tile.Y}", $"feature Backwoods {treeTile.X} {treeTile.Y}"];
        foreach (var thing in things)
            GuestSide.SetSkin(thing, PaintTools, SkinsOf(thing)[^1], Player);

        foreach (var wait in WarpGuest(ctx, "Backwoods", tile.ToPoint() + new Point(0, 2)))
            yield return wait;
        foreach (var thing in things)
            foreach (var wait in BothSee(ctx, SkinsOf(thing)[^1], thing))
                yield return wait;
    }

    static IEnumerable<Wait> WhoseMods(TestContext ctx) =>
        GuestGets(ctx, "True", "A mod of the host is there", nameof(GuestSide.IsModLoaded), PaintTools)
            .Concat(GuestGets(ctx, "False", "A mod nobody has is there", nameof(GuestSide.IsModLoaded), "Someone.Removed"));
}
#endif
