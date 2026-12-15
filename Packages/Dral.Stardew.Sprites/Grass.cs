using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// One tuft of grass on a tile. `Variant` is which of the three sprites it shows.
public sealed record GrassTuft(int Variant, Vector2 Position, bool Flipped = false);

public closed partial record DrawableWorldObject
{
    /// Grass. `Type` is the game's number for it (1 is normal grass, 7 is blue).
    public sealed record Grass(int Type) : DrawableWorldObject
    {
        static readonly Point Size = new(15, 20);

        public required IReadOnlyList<GrassTuft> Tufts { get; init; }

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            /// Alternative textures only have one sprite
            var hasVariants = sheetSize.X >= Size.X * 3;
            return Tufts
                .OrderBy(tuft => tuft.Position.Y)
                .ThenBy(tuft => tuft.Position.X)
                .Select(tuft => new SheetPart(new(hasVariants ? tuft.Variant * Size.X : 0, 0, Size.X, Size.Y), tuft.Position)
                {
                    Flipped = tuft.Flipped,
                });
        }
    }
}
