using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// The sides and corners of a floor that have the same floor (or the edge of the map) next to them
[Flags]
public enum FloorNeighbours
{
    None = 0,
    North = 1,
    East = 2,
    South = 4,
    West = 8,
    NorthEast = 16,
    NorthWest = 32,
    SouthEast = 64,
    SouthWest = 128,
    All = 255,
}

/// How a floor joins with its neighbours; the same names as the game's FloorPathConnectType
public enum FloorConnection
{
    Default,
    Path,
    CornerDecorated,
    Random,
}

public closed partial record DrawableWorldObject
{
    /// A floor or path. `Id` is its key in Data/FloorsAndPaths. Its shadow isn't included.
    public sealed record Flooring(string Id) : DrawableWorldObject
    {
        public FloorNeighbours Neighbours { get; init; } = FloorNeighbours.None;
        public FloorConnection Connection { get; init; } = FloorConnection.Default;
        public int CornerSize { get; init; } = 4;

        /// Which of the 16 tiles to show, for floors that don't join but show a random tile
        public int RandomView { get; init; } = 0;

        /// Tiles in the sheet (16 to a row), in the game's order
        static readonly (FloorNeighbours sides, int tile)[] Tiles =
        [
            (FloorNeighbours.None, 0),
            (FloorNeighbours.East | FloorNeighbours.South, 1),
            (FloorNeighbours.East | FloorNeighbours.South | FloorNeighbours.West, 2),
            (FloorNeighbours.South | FloorNeighbours.West, 3),
            (FloorNeighbours.South, 16),
            (FloorNeighbours.North | FloorNeighbours.East | FloorNeighbours.South, 17),
            (FloorNeighbours.North | FloorNeighbours.East | FloorNeighbours.South | FloorNeighbours.West, 18),
            (FloorNeighbours.North | FloorNeighbours.South | FloorNeighbours.West, 19),
            (FloorNeighbours.North | FloorNeighbours.South, 32),
            (FloorNeighbours.North | FloorNeighbours.East, 33),
            (FloorNeighbours.North | FloorNeighbours.East | FloorNeighbours.West, 34),
            (FloorNeighbours.North | FloorNeighbours.West, 35),
            (FloorNeighbours.North, 48),
            (FloorNeighbours.East, 49),
            (FloorNeighbours.East | FloorNeighbours.West, 50),
            (FloorNeighbours.West, 51),
        ];
        const FloorNeighbours Sides = FloorNeighbours.North | FloorNeighbours.East | FloorNeighbours.South | FloorNeighbours.West;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            var tile =
                Connection is FloorConnection.Random
                    ? Tiles[RandomView].tile
                    : Tiles.First(x => x.sides == (Neighbours & Sides)).tile;
            yield return new(new(tile % 16 * 16, tile / 16 * 16, 16, 16), Vector2.Zero);

            if (Connection is not (FloorConnection.Default or FloorConnection.CornerDecorated))
                yield break;

            /// Where floors go around a corner with something else in it
            var size = CornerSize;
            var far = 16 - size;
            if (IsInnerCorner(FloorNeighbours.North | FloorNeighbours.West, FloorNeighbours.NorthWest))
                yield return new(new(64 - size, 48 - size, size, size), new(0, 0));
            if (IsInnerCorner(FloorNeighbours.North | FloorNeighbours.East, FloorNeighbours.NorthEast))
                yield return new(new(16, 48 - size, size, size), new(far, 0));
            if (IsInnerCorner(FloorNeighbours.South | FloorNeighbours.East, FloorNeighbours.SouthEast))
                /// The game always puts this one at 12 for default floors
                yield return new(new(16, 0, size, size), new(far, Connection is FloorConnection.Default ? 12 : far));
            if (IsInnerCorner(FloorNeighbours.South | FloorNeighbours.West, FloorNeighbours.SouthWest))
                yield return new(new(64 - size, 0, size, size), new(0, far));
        }

        bool IsInnerCorner(FloorNeighbours sides, FloorNeighbours corner) =>
            (Neighbours & sides) == sides && (Neighbours & corner) == 0;
    }
}
