using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// The sides of a fence that have a fence it connects to
[Flags]
public enum FenceNeighbours
{
    None = 0,
    North = 1,
    East = 2,
    South = 4,
    West = 8,
}

public closed partial record DrawableWorldObject
{
    /// A fence or gate. `Id` is its key in Data/Fences. A torch on it isn't included, and gates never look broken.
    ///
    /// The sheet of a gate only has the gates: in the game they're further down in the sheet of a fence.
    public sealed record Fence(string Id) : DrawableWorldObject
    {
        public FenceNeighbours Neighbours { get; init; } = FenceNeighbours.None;
        public bool IsGate { get; init; } = false;
        public bool IsOpen { get; init; } = false;
        public bool Broken { get; init; } = false;

        const FenceNeighbours N = FenceNeighbours.North;
        const FenceNeighbours E = FenceNeighbours.East;
        const FenceNeighbours S = FenceNeighbours.South;
        const FenceNeighbours W = FenceNeighbours.West;

        public override IEnumerable<SheetPart> Parts(Point sheetSize) => IsGate ? Gate() : [Post()];

        SheetPart Post()
        {
            var piece = Broken
                ? 1
                : Neighbours switch
                {
                    E | S or N | E | S => 0,
                    S | W or N | S | W => 2,
                    N or N | S => 3,
                    E | S | W or N | E | S | W => 4,
                    N | E => 6,
                    E | W or N | E | W => 7,
                    N | W => 8,
                    W => 9,
                    E => 10,
                    _ => 5,
                };
            /// Three to a row
            return new(new(piece % 3 * 16, piece / 3 * 32, 16, 32), new(0, -16));
        }

        IEnumerable<SheetPart> Gate()
        {
            var x = IsOpen ? 24 : 0;
            return Neighbours switch
            {
                E | W => [new(new(x, 0, 24, 32), new(-4, -16))],
                W => [new(new(x, 64, 24, 48), new(-4, -32))],
                E => [new(new(x, 112, 24, 48), new(-4, -32))],
                N => [new(new(x, 160, 24, 32), new(5, -21))],
                S => [new(new(x, 192, 24, 32), new(5, -21))],
                N | S =>
                [
                    new(new(IsOpen ? 16 : 0, 32, 16, 16), new(5, -21)),
                    new(new(IsOpen ? 16 : 0, 48, 16, 16), new(5, -5)),
                ],
                /// Doesn't fit between these, so it's closed and on its own
                _ => [new(new(32, 32, 16, 32), new(0, -16))],
            };
        }
    }
}
