using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// The season a plant shows, with the game's numbers for them
public enum LeafSeason
{
    Spring = 0,
    Summer = 1,
    Fall = 2,
    Winter = 3,
}

public closed partial record DrawableWorldObject
{
    /// A fruit tree. `Id` is its key in Data/FruitTrees. The fruit on it isn't included.
    public sealed record FruitTree(string Id) : DrawableWorldObject
    {
        public const int FullGrown = 4;

        public int GrowthStage { get; init; } = FullGrown;

        /// All seasons are in one sheet
        public LeafSeason Season { get; init; } = LeafSeason.Spring;
        public bool Stump { get; init; } = false;
        public bool Flipped { get; init; } = false;
        public float ShakeRotation { get; init; } = 0f;

        /// Gray for a few days after it was struck by lightning
        public bool StruckByLightning { get; init; } = false;

        /// Stands on a stone tile in the greenhouse
        public bool OnGreenhouseTile { get; init; } = false;

        /// Saplings don't stand exactly in the middle of their tile
        public Vector2 SaplingOffset { get; init; } = Vector2.Zero;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            if (OnGreenhouseTile)
                yield return new(new(669, 1957, 16, 16), Vector2.Zero) { From = SheetSource.Cursors };

            if (GrowthStage < FullGrown)
            {
                yield return new(new(Math.Clamp(GrowthStage, 0, 3) * 48, 0, 48, 80), new Vector2(-16, -68) + SaplingOffset)
                {
                    Flipped = Flipped,
                    Rotation = ShakeRotation,
                    Pivot = new(24, 80),
                };
                yield break;
            }

            var color = StruckByLightning ? Color.Gray : Color.White;
            var x = (12 + ((int)Season * 3)) * 16;

            /// Leaves on the ground
            if (!Stump)
                yield return new(new(x, 64, 48, 16), new(-16, 0)) { Color = color, Flipped = Flipped };

            yield return new(new(384, 48, 48, 32), new(-16, -16)) { Color = color, Flipped = Flipped };

            if (!Stump)
                yield return new(new(x, 0, 48, 64), new(-16, -64))
                {
                    Color = color,
                    Flipped = Flipped,
                    Rotation = ShakeRotation,
                    Pivot = new(24, 80),
                };
        }
    }
}
