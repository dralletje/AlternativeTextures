using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites.Tests;

public class PlantTests
{
    /// The main part, without shadows
    static SheetPart Own(DrawableWorldObject drawable, int width = 512, int height = 512) =>
        drawable.Parts(new(width, height)).Single(part => part.From is SheetSource.Own);

    [Fact]
    public void Tea_bush_moves_through_its_row_as_it_grows_and_gets_leaves()
    {
        Assert.Equal(new(0, 0, 16, 32), Own(new DrawableWorldObject.Bush(BushSize.Tea) { TeaStage = 0 }).Source);
        Assert.Equal(new(32, 0, 16, 32), Own(new DrawableWorldObject.Bush(BushSize.Tea)).Source);
        Assert.Equal(new(48, 0, 16, 32), Own(new DrawableWorldObject.Bush(BushSize.Tea) { Berries = true }).Source);
    }

    [Fact]
    public void Berries_are_the_second_sprite_except_in_town()
    {
        var bush = new DrawableWorldObject.Bush(BushSize.Medium) { Berries = true };
        Assert.Equal(new(32, 0, 32, 48), Own(bush).Source);
        Assert.Equal(new(0, 0, 32, 32), Own(bush with { Town = true }).Source);
    }

    [Fact]
    public void Bush_without_a_shadow_is_one_part() =>
        Assert.Single(new DrawableWorldObject.Bush(BushSize.Large) { Shadow = false }.Parts(new(48, 48)));

    [Fact]
    public void Fruit_tree_shows_its_season()
    {
        var parts = new DrawableWorldObject.FruitTree("633") { Season = LeafSeason.Fall }.Parts(new(432, 80)).ToList();
        Assert.Equal([new(288, 64, 48, 16), new(384, 48, 48, 32), new(288, 0, 48, 64)], parts.Select(part => part.Source));
    }

    [Fact]
    public void Fruit_tree_stump_and_sapling_are_one_part()
    {
        Assert.Equal(new(384, 48, 48, 32), Own(new DrawableWorldObject.FruitTree("633") { Stump = true }).Source);
        Assert.Equal(new(96, 0, 48, 80), Own(new DrawableWorldObject.FruitTree("633") { GrowthStage = 2 }).Source);
    }

    [Fact]
    public void Grass_is_drawn_back_to_front_and_textures_with_one_sprite_only_use_that()
    {
        var grass = new DrawableWorldObject.Grass(1) { Tufts = [new(2, new(0, 8)), new(1, new(0, 0))] };
        Assert.Equal([15, 30], grass.Parts(new(45, 240)).Select(part => part.Source.X));
        Assert.Equal([0, 0], grass.Parts(new(15, 20)).Select(part => part.Source.X));
    }

    [Fact]
    public void Flowers_have_a_tinted_part_on_top()
    {
        var parts = new DrawableWorldObject.Crop("453") { Sprite = 5, TintedSprite = 6, Tint = Color.Red }.Parts(new(128, 32)).ToList();
        Assert.Equal([(80, Color.White), (96, Color.Red)], parts.Select(part => (part.Source.X, part.Color)));
    }

    [Fact]
    public void Dead_crops_dont_use_their_own_sheet() =>
        Assert.Equal(SheetSource.Crops, Assert.Single(new DrawableWorldObject.Crop("453") { DeadSprite = 1 }.Parts(new(128, 32))).From);

    [Fact]
    public void All_stages_is_the_row_as_far_as_the_sheet_has_it()
    {
        var crop = new DrawableWorldObject.Crop("453") { AllStages = true };
        Assert.Equal(new(0, 0, 128, 32), Own(crop).Source);
        Assert.Equal(new(0, 0, 96, 32), Own(crop, width: 96).Source);
    }
}
