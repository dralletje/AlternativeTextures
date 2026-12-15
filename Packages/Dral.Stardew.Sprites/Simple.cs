using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

public closed partial record DrawableWorldObject
{
    /// A stump, log, boulder or meteorite. `SheetIndex` is its tile in `SheetName`, or in the game's normal objects.
    public sealed record Clump(int SheetIndex, string? SheetName = null) : DrawableWorldObject
    {
        /// In tiles
        public Point Size { get; init; } = new(2, 2);

        public override IEnumerable<SheetPart> Parts(Point sheetSize) => [new(new(0, 0, Size.X * 16, Size.Y * 16), Vector2.Zero)];
    }

    /// A giant crop. `Id` is its key in Data/GiantCrops.
    public sealed record GiantCrop(string Id) : DrawableWorldObject
    {
        /// The tiles it stands on. The sprite is one tile higher.
        public Point Size { get; init; } = new(3, 3);

        public override IEnumerable<SheetPart> Parts(Point sheetSize) =>
            [new(new(0, 0, Size.X * 16, (Size.Y + 1) * 16), new(0, -16))];
    }

    /// The mailbox of the farmhouse. The game draws it as a part of that building.
    public sealed record Mailbox : DrawableWorldObject
    {
        public override IEnumerable<SheetPart> Parts(Point sheetSize) => [new(new(0, 0, 16, 32), new(0, -16))];
    }

    /// A strip of wallpaper. `Index` is which one in the game's own sheet.
    public sealed record Wallpaper(int Index) : DrawableWorldObject
    {
        public override IEnumerable<SheetPart> Parts(Point sheetSize) => [new(new(0, 0, 16, 48), Vector2.Zero)];
    }

    /// An animal, pet, horse, monster or person, standing still and facing down. `Texture` is the name of the game's
    /// texture for it.
    public sealed record Creature(string Texture) : DrawableWorldObject
    {
        public Point SpriteSize { get; init; } = new(16, 32);

        public override IEnumerable<SheetPart> Parts(Point sheetSize) =>
            [new(new(0, 0, SpriteSize.X, SpriteSize.Y), new(0, 16 - SpriteSize.Y))];
    }

    /// The floor of a room, not to be confused with `Flooring`. `Index` is which one in the game's own sheet.
    public sealed record RoomFloor(int Index) : DrawableWorldObject
    {
        public override IEnumerable<SheetPart> Parts(Point sheetSize) => [new(new(0, 0, 32, 32), Vector2.Zero)];
    }
}
