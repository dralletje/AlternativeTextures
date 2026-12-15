using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// With the game's numbers for them
public enum BushSize
{
    Small = 0,
    Medium = 1,
    Large = 2,
    Tea = 3,
    Walnut = 4,
}

public closed partial record DrawableWorldObject
{
    /// A bush. Its sheet only has the bush in one season; `Sheltered` is for picking that season.
    public sealed record Bush(BushSize Size) : DrawableWorldObject
    {
        public bool Flipped { get; init; } = false;

        /// Shows its berries, tea leaves or walnut
        public bool Berries { get; init; } = false;

        /// The neater bushes in town. Medium ones are less tall, and never show berries.
        public bool Town { get; init; } = false;

        /// How far a tea bush has grown: 0, 1 or 2
        public int TeaStage { get; init; } = 2;

        public bool Shadow { get; init; } = true;

        /// Doesn't notice the seasons, such as in a greenhouse
        public bool Sheltered { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            var tiles = Size switch
            {
                BushSize.Small or BushSize.Tea => 1,
                BushSize.Large => 3,
                _ => 2,
            };
            var isMediumInTown = Town && Size is BushSize.Medium;
            /// These have a row of leaves below the point they stand on
            var isTall = Size is BushSize.Large || (Size is BushSize.Medium && !isMediumInTown);

            if (Shadow)
                yield return tiles is 1
                    ? new(new(0, 0, 12, 7), new(2, 12)) { From = SheetSource.Shadow }
                    : new(new(663, 1011, 41, 30), new(tiles is 2 ? -4.75f : 3.25f, -4))
                    {
                        From = SheetSource.Cursors,
                        Flipped = Flipped,
                    };

            var x = Size switch
            {
                BushSize.Tea => (TeaStage + (Berries ? 1 : 0)) * 16,
                /// The game has no sprite with berries for the others
                BushSize.Medium or BushSize.Walnut when Berries && !isMediumInTown => 32,
                _ => 0,
            };
            yield return new(new(x, 0, tiles * 16, isTall ? 48 : 32), new(0, isTall ? -32 : -16)) { Flipped = Flipped };
        }
    }
}
