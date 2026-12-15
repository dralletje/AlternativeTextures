#if INGAME_TESTS
using System;
using System.Collections.Generic;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Paintables;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Menus;
using StardewValley.Monsters;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Animals, pets, children and monsters drawn with textures from the example pack.
static class CreatureTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            /// Each of these is drawn by different code in the game
            MonsterTest("Skeleton", "drawn by Character.draw", tile => new Skeleton(tile)),
            MonsterTest("Green Slime", "has its own draw", tile => new GreenSlime(tile)),
            MonsterTest("Bat", "flies, so drawn above all layers", tile => new Bat(tile)),
            MonsterTest("Ghost", "flies, so drawn above all layers", tile => new Ghost(tile)),
            new("Creatures: farm animal shows its texture, and its normal look again once cleared", FarmAnimal),
            NpcTest("Cat", tile => new Pet((int)tile.X, (int)tile.Y, "0", "Cat")),
            NpcTest("Dog", tile => new Pet((int)tile.X, (int)tile.Y, "0", "Dog")),
            NpcTest("Horse", tile => new Horse(Guid.NewGuid(), (int)tile.X, (int)tile.Y)),
            new("Creatures: villager shows its texture, and its normal look again once cleared", ctx => NpcBody(ctx, "Abigail", tile => CreateVillager())),
            new("Creatures: villager has the portrait of its texture, and its normal one again once cleared", Portrait),
            new("Creatures: villager has its texture and portrait in a cutscene too", Cutscene),
            NpcTest("Toddler_Male_Light", tile => CreateChild(age: 3)),
            new("Creatures: child texture follows it from baby to toddler", ChildGrowingUp),
            new("Creatures: farm animal texture follows it from baby to adult", GrowingUp),
            new("Creatures: sheep texture follows it being sheared", Shearing),
            new("Creatures: farm animal looks normal when the pack has no texture for its age", NoTextureForAge),
        ];

    static InGameTest MonsterTest(string name, string how, Func<Vector2, Monster> create) =>
        new($"Creatures: {name} ({how}) shows its texture, and its normal look again once cleared", ctx => MonsterBody(ctx, name, create));

    static IEnumerable<Wait> MonsterBody(TestContext ctx, string name, Func<Vector2, Monster> create)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var location = Game1.currentLocation;
        var monster = create(FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(4, 2)) * 64f);
        /// Just stand there: these tests are about looks
        monster.DamageToFarmer = 0;
        location.characters.Add(monster);
        ctx.Defer(() => location.characters.Remove(monster));

        foreach (var wait in ShowsAndClears(ctx, monster, TextureType.Character.WithName(name)))
            yield return wait;
    }

    static InGameTest NpcTest(string name, Func<Vector2, NPC> create) =>
        new($"Creatures: {name} shows its texture, and its normal look again once cleared", ctx => NpcBody(ctx, name, create));

    static IEnumerable<Wait> NpcBody(TestContext ctx, string name, Func<Vector2, NPC> create)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var npc = AddNpc(ctx, create);
        foreach (var wait in ShowsAndClears(ctx, npc, TextureType.Character.WithName(name)))
            yield return wait;
    }

    static NPC AddNpc(TestContext ctx, Func<Vector2, NPC> create)
    {
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(3, 2));
        var npc = create(tile);
        npc.currentLocation = location;
        npc.Position = tile * 64f;
        location.characters.Add(npc);
        ctx.Defer(() => location.characters.Remove(npc));
        return npc;
    }

    static Child CreateChild(int age)
    {
        var child = new Child("Test", isMale: true, isDarkSkinned: false, Game1.player) { Age = age };
        child.reloadSprite();
        return child;
    }

    static IEnumerable<Wait> Portrait(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var villager = AddNpc(ctx, tile => CreateVillager());
        var normal = ctx.NotNull(villager.Portrait, "Her normal portrait");
        var texture = Texture("Abigail");
        ctx.Equal(normal.Width, ctx.NotNull(texture.Portrait, "Portrait in the pack").Width, "Width of the portraits");

        Paint(villager, texture);
        ctx.Equal(texture.Portrait!.Name, villager.Portrait.Name, "Portrait after painting");

        /// Happy
        Game1.activeClickableMenu = new DialogueBox(new Dialogue(villager, null, "Do you like my raincoat?$h"));
        ctx.Defer(() => Game1.activeClickableMenu = null);
        yield return Wait.Draws(90);
        Game1.activeClickableMenu = null;

        villager.portraitOverridden = true;
        ctx.True(ReferenceEquals(normal, villager.Portrait), "One that a cutscene chose goes first");
        villager.portraitOverridden = false;

        Paint(villager, null);
        ctx.True(ReferenceEquals(normal, villager.Portrait), $"The normal portrait is back after clearing, got {villager.Portrait.Name}");
    }

    static IEnumerable<Wait> Cutscene(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var texture = Texture("Abigail");
        var villager = ctx.NotNull(Game1.getCharacterFromName("Abigail"), "The real Abigail");
        ctx.Defer(() => Paint(villager, null));
        Paint(villager, texture);

        var tile = Game1.player.TilePoint;
        Game1.currentLocation.startEvent(
            new Event($"none/{tile.X} {tile.Y}/farmer {tile.X} {tile.Y} 1 Abigail {tile.X + 2} {tile.Y} 3/skippable/pause 1000/speak Abigail \"It's raining!$h\"/pause 100/end")
        );
        yield return Wait.Until(() => Game1.activeClickableMenu is DialogueBox, "Abigail to say something");
        var actor = ctx.NotNull(Game1.CurrentEvent?.getActorByName("Abigail"), "Abigail in the cutscene");
        ctx.False(ReferenceEquals(villager, actor), "She's a copy");
        yield return Wait.Draws(90);
        ctx.Equal(texture.Texture.Name, actor.Sprite.Texture.Name, "Her texture in the cutscene");
        ctx.Equal(texture.Portrait!.Name, actor.Portrait.Name, "Her portrait in the cutscene");

        actor.spriteOverridden = true;
        actor.Sprite.LoadTexture("Characters\\Abigail_Beach");
        yield return Wait.Draws(5);
        ctx.False(actor.Sprite.Texture.Name.Contains(VillagerPackId), "A sheet that the cutscene chose goes first");
        actor.spriteOverridden = false;
        actor.Sprite.LoadTexture("Characters\\Abigail");
        yield return Wait.Draws(5);
        ctx.Equal(texture.Texture.Name, actor.Sprite.Texture.Name, "Her texture after that");

        for (var i = 0; i < 40 && Game1.CurrentEvent is not null; i++)
        {
            if (Game1.activeClickableMenu is DialogueBox box)
                box.receiveLeftClick(0, 0);
            yield return Wait.Ticks(15);
        }
        yield return Wait.Until(() => Game1.CurrentEvent is null && StardewModdingAPI.Context.IsPlayerFree, "the cutscene to end");
    }

    static IEnumerable<Wait> ChildGrowingUp(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var child = (Child)AddNpc(ctx, tile => CreateChild(age: 0));
        Paint(child, Texture("Baby_Light"));
        yield return Wait.Draws(3);
        ctx.Equal(Texture("Baby_Light").Texture.Name, child.Sprite.Texture.Name, "Texture of the baby");

        child.Age = 3;
        child.reloadSprite();
        yield return Wait.Draws(3);
        ctx.Equal(Texture("Toddler_Male_Light").Texture.Name, child.Sprite.Texture.Name, "Texture of the toddler");
    }

    static IEnumerable<Wait> FarmAnimal(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var chicken = AddAnimal(ctx, "White Chicken", adult: true);
        foreach (var wait in ShowsAndClears(ctx, chicken, TextureType.Character.WithName("White Chicken")))
            yield return wait;
    }

    static IEnumerable<Wait> GrowingUp(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var chicken = AddAnimal(ctx, "White Chicken", adult: false);
        var baby = Texture("BabyWhite Chicken");
        var adult = Texture("White Chicken");

        Paint(chicken, baby);
        yield return Wait.Draws(3);
        ctx.Equal(baby.Texture.Name, chicken.Sprite.Texture.Name, "Texture of the chick");

        chicken.growFully();
        yield return Wait.Draws(3);
        ctx.Equal(adult.Texture.Name, chicken.Sprite.Texture.Name, "Texture of the grown chicken");
    }

    static IEnumerable<Wait> Shearing(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var sheep = AddAnimal(ctx, "Sheep", adult: true);
        sheep.currentProduce.Value = "440";
        var woolly = Texture("Sheep");
        var sheared = Texture("ShearedSheep");

        Paint(sheep, woolly);
        yield return Wait.Draws(3);
        ctx.Equal(woolly.Texture.Name, sheep.Sprite.Texture.Name, "Texture of the sheep with wool");

        sheep.currentProduce.Value = null;
        sheep.ReloadTextureIfNeeded();
        yield return Wait.Draws(3);
        ctx.Equal(sheared.Texture.Name, sheep.Sprite.Texture.Name, "Texture of the sheared sheep");
    }

    static IEnumerable<Wait> NoTextureForAge(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        /// The example pack has Brown Cow and White Chicken, but nothing for a grown Duck
        var duck = AddAnimal(ctx, "Duck", adult: true);
        var normal = duck.Sprite.Texture;
        ctx.Null(ExampleTexture(TextureType.Character.WithName("Duck"), 0), "Example pack texture for a grown duck");

        Paint(duck, Texture("BabyWhite Chicken"));
        yield return Wait.Draws(3);
        ctx.True(ReferenceEquals(normal, duck.Sprite.Texture), $"Duck keeps the game's texture, got '{duck.Sprite.Texture.Name}'");
    }

    ///////////////////////////////////////////////////////////////

    static IEnumerable<Wait> ShowsAndClears(TestContext ctx, Character character, ModelIdentifier model)
    {
        yield return Wait.Draws(3);
        var normal = character.Sprite.Texture;
        var texture = Texture(model.String);

        Paint(character, texture);
        yield return Wait.Draws(3);
        ctx.Equal(texture.Texture.Name, character.Sprite.Texture.Name, "Texture after painting");
        if (model.String is "Abigail")
            ctx.Equal(normal.Bounds, texture.Texture.Bounds, "Size of the sheet, which has to have all of the game's animations");
        var source = character.Sprite.SourceRect;
        ctx.True(
            texture.Texture.Bounds.Contains(source) && source is { Width: > 0, Height: > 0 },
            $"Drawn part {source} is inside the texture {texture.Texture.Bounds}"
        );

        Paint(character, null);
        yield return Wait.Draws(3);
        ctx.True(ReferenceEquals(normal, character.Sprite.Texture), $"The game's own texture is back after clearing, got '{character.Sprite.Texture.Name}'");
    }

    static void Paint(Character character, AlternativeTextureModel? texture) =>
        new PaintableFromModData(character.modData) { ModelIdentifier = TextureType.Character.WithName(character.Name) }.ApplyTexture(
            texture?.UniqueIdentifierWithoutSeason
        );

    static AlternativeTextureModel Texture(string name) =>
        AlternativeTextures.textureManager.GetTexture(
            new(name is "Abigail" ? VillagerPackId : ExamplePackId, TextureType.Character.WithName(name), 0, Game1.season)
        ) ?? throw new TestFailedException($"The example packs have no texture for {name}");

    static FarmAnimal AddAnimal(TestContext ctx, string type, bool adult)
    {
        var location = Game1.currentLocation;
        var id = Game1.Multiplayer.getNewID();
        var animal = new FarmAnimal(type, id, Game1.player.UniqueMultiplayerID);
        if (adult)
            animal.growFully();
        animal.Position = FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(3, 2)) * 64f;
        location.animals.Add(id, animal);
        ctx.Defer(() => location.animals.Remove(id));
        return animal;
    }
}
#endif
