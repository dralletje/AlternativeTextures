using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites.Tests;

/// Mostly about the sheets of packs: how the game's own look is compared with the game in Dral.Stardew.Tests
public class PlacedThingTests
{
    static List<SheetPart> Own(DrawableWorldObject drawable, int width, int height) =>
        [.. drawable.Parts(new(width, height)).Where(part => part.From is SheetSource.Own)];

    [Fact]
    public void Machine_that_is_on_shows_its_second_sprite_when_the_sheet_has_one()
    {
        var furnace = new DrawableWorldObject.PlacedObject("(BC)13") { SpriteOffset = 1 };
        Assert.Equal(new(16, 0, 16, 32), Assert.Single(Own(furnace, 32, 32)).Source);
        Assert.Equal(new(0, 0, 16, 32), Assert.Single(Own(furnace, 16, 32)).Source);
    }

    [Fact]
    public void Larger_sprites_stand_on_the_same_tile()
    {
        var part = Assert.Single(Own(new DrawableWorldObject.PlacedObject("(BC)13") { SpriteSize = new(32, 48) }, 64, 48));
        Assert.Equal(new(0, 0, 32, 48), part.Source);
        Assert.Equal(new(0, -32), part.Position);
    }

    [Fact]
    public void Auto_petter_has_a_body_and_a_hand_unless_the_sheet_only_has_one_sprite()
    {
        var petter = new DrawableWorldObject.PlacedObject("(BC)272");
        Assert.Equal([new(16, 0, 16, 32), new(32, 0, 16, 32)], Own(petter, 48, 32).Select(part => part.Source));
        Assert.Equal(new(0, 0, 16, 32), Assert.Single(Own(petter, 16, 32)).Source);
    }

    [Fact]
    public void Gates_fit_in_the_sheet_of_a_pack()
    {
        var sheet = new Rectangle(0, 0, 48, 224);
        Assert.All(
            from neighbours in Enumerable.Range(0, 16)
            from open in new[] { false, true }
            from part in new DrawableWorldObject.Fence("325") { IsGate = true, IsOpen = open, Neighbours = (FenceNeighbours)neighbours }.Parts(sheet.Size)
            select part.Source,
            source => Assert.True(sheet.Contains(source), $"{source}")
        );
    }

    [Fact]
    public void Bed_has_a_front_next_to_it() =>
        Assert.Equal(
            [new(0, 0, 48, 64), new(48, 0, 48, 64)],
            Own(new DrawableWorldObject.Furniture("(F)2052") { Source = new(0, 0, 48, 64), HasFront = true }, 96, 64).Select(part => part.Source)
        );

    static readonly DrawableWorldObject.Building Building = new("Cabin")
    {
        Tiles = new(5, 3),
        Height = 112,
        Shadow = false,
        Variant = new(80, 0),
        Layers = [new(new(0, 0, 80, 112), Vector2.Zero) { HasVariants = true }, new(new(0, 112, 16, 16), new(32, 96))],
    };

    [Fact]
    public void Only_the_layers_with_variants_move_to_the_variant()
    {
        var parts = Own(Building, 240, 128);
        Assert.Equal([new(80, 0, 80, 112), new(0, 112, 16, 16)], parts.Select(part => part.Source));
        Assert.Equal([new(0, -64), new(32, 32)], parts.Select(part => part.Position));
    }

    [Fact]
    public void Shadow_is_as_wide_as_the_building() =>
        Assert.Equal(
            [656, 672, 672, 672, 688],
            (Building with { Shadow = true }).Parts(new(240, 128)).Where(part => part.From is SheetSource.Cursors).Select(part => part.Source.X)
        );

    [Fact]
    public void Lid_of_the_shipping_bin_is_the_games_unless_the_sheet_has_it()
    {
        var bin = Building with { Layers = [], HasLid = true };
        Assert.Equal(SheetSource.Cursors, Assert.Single(bin.Parts(new(32, 32))).From);
        Assert.Equal(SheetSource.Own, Assert.Single(bin.Parts(new(64, 32))).From);
    }
}
