using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

public closed partial record DrawableWorldObject
{
    /// A crop. `SeedId` is its key in Data/Crops. Its sheet is one row: first two sprites for seeds, then the stages.
    public sealed record Crop(string SeedId) : DrawableWorldObject
    {
        const int RowWidth = 128;

        /// Which sprite of the row it shows
        public int Sprite { get; init; } = 0;

        /// The sprite that is drawn over it in `Tint`, for full grown flowers
        public int? TintedSprite { get; init; } = null;
        public Color Tint { get; init; } = Color.White;

        public bool Flipped { get; init; } = false;

        /// Young crops don't stand exactly in the middle of their tile
        public Vector2 Offset { get; init; } = Vector2.Zero;

        /// Which of the four dead crops it shows, when it's dead. They are the same for every crop.
        public int? DeadSprite { get; init; } = null;

        /// The whole row next to each other instead of only how it looks now, to tell textures of a young crop apart
        public bool AllStages { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize)
        {
            if (AllStages)
            {
                /// Alternative textures can leave out sprites at the end of the row
                yield return new(new(0, 0, Math.Min(RowWidth, sheetSize.X), 32), new(0, -16));
                yield break;
            }

            var position = new Vector2(0, -16) + Offset;
            if (DeadSprite is { } dead)
            {
                yield return new(new(192 + (dead * 16), 384, 16, 32), position) { From = SheetSource.Crops, Flipped = Flipped };
                yield break;
            }

            yield return new(new(Sprite * 16, 0, 16, 32), position) { Flipped = Flipped };
            if (TintedSprite is { } tinted)
                yield return new(new(tinted * 16, 0, 16, 32), position) { Color = Tint, Flipped = Flipped };
        }
    }
}
