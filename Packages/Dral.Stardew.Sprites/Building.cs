using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// One of the sprites of a building. `Position` is from the top left of the building's main sprite.
public sealed record BuildingLayer(Rectangle Source, Vector2 Position)
{
    /// The name of the texture it's from, when that isn't the building's own
    public string? From { get; init; } = SheetSource.Own;
    public Color Color { get; init; } = Color.White;

    /// Looks different per season or upgrade, see `Building.Variant`
    public bool HasVariants { get; init; } = false;
}

public closed partial record DrawableWorldObject
{
    /// A finished building. `Type` is its key in Data/Buildings. The colors it's painted in aren't included, and neither
    /// is what the game puts on top of some of them: the hands of the gold clock, fish, and what's ready to collect.
    public sealed record Building(string Type) : DrawableWorldObject
    {
        /// The game's own skin it has. They only differ in texture.
        public string? Skin { get; init; } = null;

        /// The tiles it stands on
        public required Point Tiles { get; init; }

        /// The height of the main sprite, which stands on the bottom of those tiles
        public required int Height { get; init; }

        /// Back to front
        public required IReadOnlyList<BuildingLayer> Layers { get; init; }

        /// Where the sprites for this season and upgrade are, from the first ones. Alternative textures only have one.
        public Point Variant { get; init; } = Point.Zero;

        public bool Shadow { get; init; } = true;

        /// The lid of the shipping bin
        public bool HasLid { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            var bottom = Tiles.Y * 16;
            if (Shadow)
                for (var x = 0; x < Tiles.X; x++)
                    yield return new(new(x is 0 ? 656 : x == Tiles.X - 1 ? 688 : 672, 394, 16, 16), new(x * 16, bottom))
                    {
                        From = SheetSource.Cursors,
                    };

            foreach (var layer in Layers)
            {
                var source = layer.Source;
                if (layer.HasVariants)
                    source.Offset(Variant);
                yield return new(source, new Vector2(0, bottom - Height) + layer.Position) { From = layer.From, Color = layer.Color };
            }

            /// Alternative textures have their lid next to the bin
            if (HasLid)
                yield return sheetSize.X >= 32 + 30
                    ? new(new(32, 0, 30, 25), new(1, -23))
                    : new(new(134, 226, 30, 25), new(1, -23)) { From = SheetSource.Cursors };
        }
    }
}
