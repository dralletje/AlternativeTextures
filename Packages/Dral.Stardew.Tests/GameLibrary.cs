using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

[assembly: AssemblyFixture(typeof(Dral.Stardew.Tests.GameLibrary))]

namespace Dral.Stardew.Tests;

/// The game's code and assets without the game: a graphics device, and the static data that drawing things needs.
/// All of that is static in the game, so these tests can't run at the same time (see xunit.runner.json).
public sealed class GameLibrary : IDisposable
{
    /// The tile where things get drawn, with space around it so tall things fit
    const int Left = 2, Above = 6;

    /// How many tiles of the world to draw
    static readonly Point Small = new(5, 8);
    public static readonly Point Large = new(13, 13);

    readonly Host host;
    readonly SpriteBatch batch;
    static readonly string Results = Environment.GetEnvironmentVariable("DRAWING_RESULTS") ?? "drawing-results";

    public GameLibrary()
    {
        var game = Environment.GetEnvironmentVariable("GAME_DIR") ?? throw new("GAME_DIR is not set, use run.sh");
        host = new Host();
        host.RunOneFrame();
        batch = new SpriteBatch(host.GraphicsDevice);

        Game1.graphics = host.Graphics;
        Game1.content = new Assets(host.Services, Path.Combine(game, "Content"));
        Game1.mouseCursors = Game1.content.Load<Texture2D>("LooseSprites\\Cursors");
        Game1.mouseCursors_1_6 = Game1.content.Load<Texture2D>("LooseSprites\\Cursors_1_6");
        Game1.locationContextData = DataLoader.LocationContexts(Game1.content);
        Game1.shadowTexture = Game1.content.Load<Texture2D>("LooseSprites\\shadow");
        Game1.cropSpriteSheet = Game1.content.Load<Texture2D>("TileSheets\\crops");
        Game1.objectSpriteSheet = Game1.content.Load<Texture2D>("Maps\\springobjects");
        /// Crops look up what they grow into
        ItemRegistry.AddTypeDefinition(new StardewValley.ItemTypeDefinitions.ObjectDataDefinition());
        ItemRegistry.AddTypeDefinition(new StardewValley.ItemTypeDefinitions.BigCraftableDataDefinition());
        ItemRegistry.AddTypeDefinition(new StardewValley.ItemTypeDefinitions.FurnitureDataDefinition());
        Game1.objectData = DataLoader.Objects(Game1.content);
        Game1.bigCraftableData = DataLoader.BigCraftables(Game1.content);
        Game1.bigCraftableSpriteSheet = Game1.content.Load<Texture2D>("TileSheets\\Craftables");
        Game1.buildingData = DataLoader.Buildings(Game1.content);
        /// A moment when the animations in the game are at their first frame
        Game1.currentGameTime = new GameTime(TimeSpan.FromMilliseconds(800), TimeSpan.Zero);
        Game1.cropData = DataLoader.Crops(Game1.content);
        Game1.fruitTreeData = DataLoader.FruitTrees(Game1.content);
        Game1.floorPathData = DataLoader.FloorsAndPaths(Game1.content);
        /// The game keeps the current location on its Game1, and its statistics (such as the day) on the player. Creating
        /// those for real starts the whole game, so these never run their constructors: they're empty.
        Game1.game1 = (Game1)RuntimeHelpers.GetUninitializedObject(typeof(Game1));
        GC.SuppressFinalize(Game1.game1);
        /// Fish ponds draw its water, which we leave out
        Game1.game1.instanceGameLocation = new GameLocation();
        Game1.currentLocation.waterColor.Value = Color.Transparent;
        var player = (Farmer)RuntimeHelpers.GetUninitializedObject(typeof(Farmer));
        player.stats = new Stats();
        /// Texts depend on it, and reading an item's data also reads its name
        typeof(Farmer).GetField(nameof(Farmer.netGender))!.SetValue(player, new Netcode.NetEnum<Gender>());
        player.teamRoot = new Netcode.NetRoot<FarmerTeam>(new FarmerTeam());
        typeof(Game1).GetField("_player", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, player);
        Game1.viewport = new xTile.Dimensions.Rectangle(0, 0, Large.X * 64, Large.Y * 64);
    }

    public static Vector2 Tile => new(Left, Above);

    public void Dispose()
    {
        batch.Dispose();
        host.Dispose();
    }

    Color[] Render(Point tiles, Action<SpriteBatch> draw, string? saveAs = null)
    {
        var device = host.GraphicsDevice;
        using var target = new RenderTarget2D(device, tiles.X * 64, tiles.Y * 64);
        device.SetRenderTarget(target);
        device.Clear(Color.Transparent);
        /// The same as the game uses for the world
        batch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            draw(batch);
        }
        finally
        {
            batch.End();
            device.SetRenderTarget(null);
        }
        if (saveAs is not null)
            Save(target, saveAs);
        var pixels = new Color[target.Width * target.Height];
        target.GetData(pixels);
        return pixels;
    }

    static void Save(Texture2D texture, string name)
    {
        Directory.CreateDirectory(Results);
        using var stream = File.Create(Path.Combine(Results, $"{name}.png"));
        texture.SaveAsPng(stream, texture.Width, texture.Height);
    }

    /// Fails when our sprite isn't the same picture as what the game draws, and saves both and their difference.
    public void AssertSame(string name, ISprite? ours, Action<SpriteBatch> game, Point? area = null)
    {
        var tiles = area ?? Small;
        Assert.NotNull(ours);
        void DrawOurs(SpriteBatch batch)
        {
            /// Our parts are in drawing order, the batch sorts by depth
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            ours.Draw(batch, Tile * 64f, Color.White, 0f, Vector2.Zero, new(4, 4), SpriteEffects.None, 0f);
        }

        var expected = Render(tiles, game);
        var actual = Render(tiles, DrawOurs);
        Assert.True(expected.Any(color => color.A > 0), $"{name}: the game drew nothing");

        if (MemoryMarshal.Cast<Color, uint>(expected).SequenceEqual(MemoryMarshal.Cast<Color, uint>(actual)))
            return;

        var different = expected.Zip(actual, (a, b) => a != b).ToArray();
        var count = different.Count(x => x);
        Render(tiles, game, $"{name} - game");
        Render(tiles, DrawOurs, $"{name} - ours");
        using var difference = new Texture2D(host.GraphicsDevice, tiles.X * 64, tiles.Y * 64);
        difference.SetData(different.Select(x => x ? Color.Red : Color.Black).ToArray());
        Save(difference, $"{name} - difference");
        Assert.Fail($"{name}: {count} pixels are different from the game. Pictures are in {Results}");
    }

    sealed class Host : Game
    {
        public readonly GraphicsDeviceManager Graphics;

        public Host() => Graphics = new(this) { GraphicsProfile = GraphicsProfile.HiDef };
    }

    /// Asset names have backslashes, which only Windows accepts in a path
    sealed class Assets(IServiceProvider services, string root) : LocalizedContentManager(services, root)
    {
        protected override Stream OpenStream(string assetName) => base.OpenStream(assetName.Replace('\\', '/'));

        public override LocalizedContentManager CreateTemporary() => new Assets(ServiceProvider, RootDirectory);
    }
}
