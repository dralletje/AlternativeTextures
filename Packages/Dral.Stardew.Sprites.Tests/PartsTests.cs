using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites.Tests;

public class TreeTests
{
    static readonly Point GameSheet = new(144, 160);

    static List<SheetPart> Parts(DrawableWorldObject.Tree tree, Point? sheet = null) => [.. tree.Parts(sheet ?? GameSheet)];

    [Fact]
    public void Full_grown_is_shadow_stump_and_top()
    {
        Assert.Equal(
            [
                new(new(663, 1011, 41, 30), new(-12.75f, -4)) { From = SheetSource.Cursors, Color = Color.White },
                new(new(32, 96, 16, 32), new(0, -16)),
                new(new(0, 0, 48, 96), new(-16, -80)) { Pivot = new(24, 96) },
            ],
            Parts(new("1"))
        );
    }

    [Fact]
    public void Without_leaves_it_has_the_bare_shadow() =>
        Assert.Equal(SheetSource.Cursors_1_6, Parts(new("1") { Leafy = false })[0].From);

    [Fact]
    public void Moss_wins_from_the_alternate_top()
    {
        Assert.Equal(48, Parts(new("1") { AlternateTop = true })[2].Source.X);
        Assert.Equal(96, Parts(new("1") { AlternateTop = true, HasMoss = true })[2].Source.X);
        Assert.Equal(128, Parts(new("1") { HasMoss = true })[1].Source.X);
    }

    [Fact]
    public void Sheets_without_the_optional_sprites_show_the_plain_tree()
    {
        var mossy = new DrawableWorldObject.Tree("1") { HasMoss = true, AlternateTop = true };
        Assert.Equal(0, Parts(mossy, new(48, 160))[2].Source.X);
        Assert.Equal(32, Parts(mossy, new(48, 160))[1].Source.X);
        /// Room for the alternate top, not for moss
        Assert.Equal(48, Parts(mossy, new(96, 160))[2].Source.X);
    }

    [Fact]
    public void A_stump_is_only_the_stump_and_shows_cracks_when_damaged()
    {
        Assert.Equal([new(new(32, 96, 16, 32), new(0, -16))], Parts(new("1") { Stump = true, Health = 5 }));
        Assert.Equal(new(new(16, 144, 16, 16), Vector2.Zero), Parts(new("1") { Stump = true, Health = 2 })[1]);
    }

    [Theory]
    [InlineData(0, 32, 128, 16)]
    [InlineData(1, 0, 128, 16)]
    [InlineData(2, 16, 128, 16)]
    [InlineData(3, 0, 96, 32)]
    [InlineData(4, 0, 96, 32)]
    public void Saplings_stand_on_the_bottom_of_the_tile(int stage, int x, int y, int height)
    {
        var part = Assert.Single(Parts(new("1") { GrowthStage = stage }));
        Assert.Equal(new(x, y, 16, height), part.Source);
        Assert.Equal(16, part.Position.Y + part.Source.Height);
    }
}

public class FlooringTests
{
    static List<SheetPart> Parts(DrawableWorldObject.Flooring floor) => [.. floor.Parts(new(64, 64))];

    [Fact]
    public void Alone() => Assert.Equal([new(new(0, 0, 16, 16), Vector2.Zero)], Parts(new("0")));

    [Fact]
    public void Joins_left_and_right() =>
        Assert.Equal(
            [new(new(32, 48, 16, 16), Vector2.Zero)],
            Parts(new("0") { Neighbours = FloorNeighbours.East | FloorNeighbours.West })
        );

    [Fact]
    public void Every_combination_of_sides_has_its_own_tile() =>
        Assert.Equal(
            16,
            Enumerable.Range(0, 16).Select(sides => Parts(new("0") { Neighbours = (FloorNeighbours)sides, Connection = FloorConnection.Path })[0].Source).Distinct().Count()
        );

    [Fact]
    public void Draws_a_corner_where_the_diagonal_is_missing() =>
        Assert.Equal(
            [new(new(32, 16, 16, 16), Vector2.Zero), new(new(16, 44, 4, 4), new(12, 0))],
            Parts(new("0") { Neighbours = FloorNeighbours.All & ~FloorNeighbours.NorthEast })
        );

    [Fact]
    public void Paths_have_no_corners() =>
        Assert.Single(Parts(new("0") { Connection = FloorConnection.Path, Neighbours = (FloorNeighbours)15 }));

    [Fact]
    public void Random_floors_ignore_their_neighbours() =>
        Assert.Equal(
            [new(new(16, 0, 16, 16), Vector2.Zero)],
            Parts(new("0") { Connection = FloorConnection.Random, RandomView = 1, Neighbours = FloorNeighbours.All })
        );
}
