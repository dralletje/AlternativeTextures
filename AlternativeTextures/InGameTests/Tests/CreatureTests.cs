#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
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
            new("Creatures: pet has its texture in a cutscene too", PetCutscene),
            new("Creatures: villager has the beach clothes of its texture, and its texture in other clothes", Clothes),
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

    static IEnumerable<Wait> Clothes(TestContext ctx)
    {
        /// Only on Ginger Island: anywhere else the game makes them change into their normal clothes
        Game1.warpFarmer("IslandSouth", 17, 22, Game1.down);
        yield return Wait.Until(() => Game1.currentLocation?.Name == "IslandSouth" && StardewModdingAPI.Context.IsPlayerFree, "the player to be on the island");
        var villager = AddNpc(ctx, tile => CreateVillager());
        var texture = Texture("Abigail");

        /// The game changes their clothes whenever this changes
        villager.shouldWearIslandAttire.Value = true;
        villager.wearIslandAttire();
        var (normal, normalPortrait) = (villager.Sprite.Texture, villager.Portrait);
        Paint(villager, texture);
        yield return Wait.Draws(60);
        var beach = ctx.NotNull(texture.SpecialTextures?.Get("Beach"), "Beach clothes in the pack");
        ctx.Equal(normal.Bounds.Size, beach.Bounds.Size, "Size of the sheet");
        ctx.Equal(normalPortrait.Width, texture.SpecialPortraits!.Get("Beach")!.Width, "Width of the portraits");
        ctx.Equal(beach.Name, villager.Sprite.Texture.Name, "At the beach");
        ctx.Equal(texture.SpecialPortraits!.Get("Beach")!.Name, villager.Portrait.Name, "Portrait at the beach");

        villager.shouldWearIslandAttire.Value = false;
        villager.wearNormalClothes();
        yield return Wait.Draws(5);
        ctx.Equal(texture.Texture.Name, villager.Sprite.Texture.Name, "Back in normal clothes");
        ctx.Equal(texture.Portrait!.Name, villager.Portrait.Name, "Portrait in normal clothes");

        /// The pack doesn't have anything for winter
        ctx.True(villager.TryLoadSprites("Characters/Abigail_Winter", out _), "Winter clothes");
        ctx.True(villager.TryLoadPortraits("Portraits/Abigail_Winter", out _), "Winter portrait");
        yield return Wait.Draws(5);
        ctx.Equal(texture.Texture.Name, villager.Sprite.Texture.Name, "In winter");
        ctx.Equal(texture.Portrait!.Name, villager.Portrait.Name, "Portrait in winter");
    }

    static IEnumerable<Wait> PetCutscene(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var kind = Game1.player.whichPetType;
        var texture = Texture(kind);
        var other = AddNpc(ctx, tile => new Pet((int)tile.X, (int)tile.Y, "1", kind));
        var pet = AddNpc(ctx, tile => new Pet((int)tile.X, (int)tile.Y, Game1.player.whichPetBreed, kind));
        pet.Name = "Whiskers";
        ctx.False(Game1.player.whichPetBreed == "1", "The other pet has another breed");
        ctx.Defer(() => Game1.CurrentEvent?.skipEvent());

        Paint(pet, texture);
        var tile = Game1.player.TilePoint;
        Game1.currentLocation.startEvent(
            new Event($"none/{tile.X} {tile.Y}/farmer {tile.X} {tile.Y} 1 pet {tile.X + 2} {tile.Y} 3/skippable/pause 60000/end")
        );
        yield return Wait.Until(() => Game1.CurrentEvent?.actors.OfType<Pet>().Any() is true, "the pet to be in the cutscene");
        yield return Wait.Draws(60);
        var actor = Game1.CurrentEvent!.actors.OfType<Pet>().First();
        ctx.False(ReferenceEquals(pet, actor), "It's a copy");
        ctx.Equal(texture.Texture.Name, actor.Sprite.Texture.Name, "Its texture in the cutscene");

        /// Looks at the pet for every draw, so this is the normal look as well
        Paint(pet, null);
        yield return Wait.Draws(5);
        ctx.False(actor.Sprite.Texture.Name == texture.Texture.Name, "It still has the texture when the pet doesn't");

        /// The next test can't go anywhere while this is going on
        Game1.CurrentEvent?.skipEvent();
        yield return Wait.Until(() => Game1.CurrentEvent is null && StardewModdingAPI.Context.IsPlayerFree, "the cutscene to end");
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
        string Wearing(string suffix) => $"changeSprite Abigail {suffix}/changePortrait Abigail {suffix}";
        Game1.currentLocation.startEvent(
            new Event(
                $"none/{tile.X} {tile.Y}/farmer {tile.X} {tile.Y} 1 Abigail {tile.X + 2} {tile.Y} 3/skippable/pause 1000/speak Abigail \"It's raining!$h\""
                    + $"/{Wearing("Beach")}/pause 1000/speak Abigail \"Not anymore!$h\""
                    + $"/{Wearing("Winter")}/pause 1000/speak Abigail \"Is that snow?\""
                    + $"/pause 100/end"
            )
        );

        DialogueBox? previous = null;
        IEnumerable<Wait> NextDialogue(string what)
        {
            for (var i = 0; i < 40 && ReferenceEquals(Game1.activeClickableMenu, previous) && previous is not null; i++)
            {
                previous.receiveLeftClick(0, 0);
                yield return Wait.Ticks(15);
            }
            yield return Wait.Until(() => Game1.activeClickableMenu is DialogueBox box && !ReferenceEquals(box, previous), what);
            previous = (DialogueBox)Game1.activeClickableMenu;
            yield return Wait.Draws(90);
        }

        foreach (var wait in NextDialogue("Abigail to talk about rain"))
            yield return wait;
        var actor = ctx.NotNull(Game1.CurrentEvent?.getActorByName("Abigail"), "Abigail in the cutscene");
        ctx.False(ReferenceEquals(villager, actor), "She's a copy");
        ctx.Equal(texture.Texture.Name, actor.Sprite.Texture.Name, "Her texture in the cutscene");
        ctx.Equal(texture.Portrait!.Name, actor.Portrait.Name, "Her portrait in the cutscene");

        foreach (var wait in NextDialogue("Abigail to talk at the beach"))
            yield return wait;
        ctx.Equal(texture.SpecialTextures!.Get("Beach")!.Name, actor.Sprite.Texture.Name, "The pack's version of what the cutscene chose");
        ctx.Equal(texture.SpecialPortraits!.Get("Beach")!.Name, actor.Portrait.Name, "The pack's version of the portrait it chose");

        foreach (var wait in NextDialogue("Abigail to talk about snow"))
            yield return wait;
        ctx.True(ReferenceEquals(Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>("Characters\\Abigail_Winter"), actor.Sprite.Texture), $"What the cutscene chose, as the pack doesn't have it, got {actor.Sprite.Texture.Name}");
        ctx.True(actor.Portrait.Name.EndsWith("Abigail_Winter"), $"The portrait it chose, got {actor.Portrait.Name}");

        /// Clothes for the season instead of for the scene
        actor.spriteOverridden = false;
        yield return Wait.Draws(5);
        ctx.Equal(texture.Texture.Name, actor.Sprite.Texture.Name, "In winter clothes in a cutscene");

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
