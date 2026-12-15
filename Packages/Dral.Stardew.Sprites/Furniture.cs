using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

public closed partial record DrawableWorldObject
{
    /// Furniture. `Id` is its qualified item id. What stands on it, and flames and screens, aren't included.
    /// Plants that are put together at random (the free cactus) only show their first sprite.
    public sealed record Furniture(string Id) : DrawableWorldObject
    {
        /// Its sprite for how it's turned, from where its sprites start
        public required Rectangle Source { get; init; }

        /// How many pixels of floor it covers from top to bottom. The sprite stands on the bottom of that.
        public int Depth { get; init; } = 16;

        public bool Flipped { get; init; } = false;

        /// Beds and fish tanks have a second sprite next to it, that goes in front of who or what is in them
        public bool HasFront { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            var first = new SheetPart(Source, new(0, Depth - Source.Height)) { Flipped = Flipped };
            return HasFront ? [first, first with { Source = Source with { X = Source.X + Source.Width } }] : [first];
        }
    }
}
