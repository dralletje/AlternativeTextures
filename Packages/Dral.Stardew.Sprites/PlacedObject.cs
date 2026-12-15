using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

public closed partial record DrawableWorldObject
{
    /// An object that stands on a tile, such as a chest, a machine or a sprinkler. `Id` is its qualified item id.
    /// Only the thing itself: not what it holds or is making, and no flames or lids that move.
    public sealed record PlacedObject(string Id) : DrawableWorldObject
    {
        const string AutoPetter = "(BC)272";

        /// 16x32 for big craftables, 16x16 for other items. Alternative textures can have another size.
        public Point SpriteSize { get; init; } = new(16, 32);

        /// Where its sprites start in the game's sheet, when that isn't what its data says
        public int? SheetIndex { get; init; } = null;

        /// How many sprites further than its first one, for example for a machine that is on
        public int SpriteOffset { get; init; } = 0;

        /// Of the auto-petter, the only thing that turns
        public float HandRotation { get; init; } = 0f;

        public bool Shadow { get; init; } = false;
        public bool Flipped { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            if (Shadow)
                yield return new(new(0, 0, 12, 7), new(2, 10.75f)) { From = SheetSource.Shadow };

            SheetPart Sprite(int offset) =>
                /// Stands on the bottom of its tile
                new(new(offset * SpriteSize.X, 0, SpriteSize.X, SpriteSize.Y), new(0, 16 - SpriteSize.Y)) { Flipped = Flipped };

            bool Has(int offset) => (offset + 1) * SpriteSize.X <= sheetSize.X;

            if (Id is AutoPetter && Has(2))
            {
                yield return Sprite(1);
                yield return Sprite(2) with { Position = new(1, -19.5f), Pivot = new(7.5f, 15.5f), Rotation = HandRotation };
                yield break;
            }

            /// Alternative textures don't always have the other sprites
            yield return Sprite(Has(SpriteOffset) ? SpriteOffset : 0);
        }
    }
}
