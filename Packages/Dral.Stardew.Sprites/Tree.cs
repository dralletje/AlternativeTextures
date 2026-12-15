using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

public closed partial record DrawableWorldObject
{
    /// A wild tree. `Type` is its key in Data/WildTrees.
    public sealed record Tree(string Type) : DrawableWorldObject
    {
        public const int FullGrown = 5;

        static readonly Rectangle Top = new(0, 0, 48, 96);
        static readonly Rectangle StumpSprite = new(32, 96, 16, 32);
        const int AlternateTopX = 48;
        const int MossX = 96;

        public int GrowthStage { get; init; } = FullGrown;
        public float Health { get; init; } = 10f;
        public bool Stump { get; init; } = false;
        public bool Flipped { get; init; } = false;
        public bool HasMoss { get; init; } = false;
        public bool Fertilized { get; init; } = false;
        public float ShakeRotation { get; init; } = 0f;

        /// Has leaves in this season: decides the shape of the shadow
        public bool Leafy { get; init; } = true;

        /// Shows its other top, such as the one with a seed or with coconuts
        public bool AlternateTop { get; init; } = false;

        public override IEnumerable<SheetPart> Parts(Point sheetSize) =>
            GrowthStage < FullGrown ? Sapling() : Grown(sheetSize);

        IEnumerable<SheetPart> Sapling()
        {
            var source = GrowthStage switch
            {
                0 => new Rectangle(32, 128, 16, 16),
                1 => new Rectangle(0, 128, 16, 16),
                2 => new Rectangle(16, 128, 16, 16),
                _ => new Rectangle(0, 96, 16, 32),
            };
            yield return new(source, new(0, 16 - source.Height))
            {
                Color = Fertilized ? Color.HotPink : Color.White,
                Flipped = Flipped,
                Rotation = ShakeRotation,
                Pivot = new(8, source.Height),
            };
        }

        IEnumerable<SheetPart> Grown(Point sheetSize)
        {
            /// Alternative textures don't always have these
            var showMoss = HasMoss && sheetSize.X >= MossX + Top.Width;
            var showAlternate = AlternateTop && sheetSize.X >= AlternateTopX + Top.Width;

            var stump = new SheetPart(StumpSprite with { X = StumpSprite.X + (showMoss ? MossX : 0) }, new(0, -16)) { Flipped = Flipped };

            if (Stump)
            {
                yield return stump;
                /// Cracks
                if (Health < 4f)
                    yield return new(new(Math.Min(2, (int)(3f - Health)) * 16, 144, 16, 16), Vector2.Zero);
                yield break;
            }

            /// Less opaque while shaking
            var shadowColor = Color.White * ((MathF.PI / 2f) - Math.Abs(ShakeRotation));
            yield return new(Leafy ? new(663, 1011, 41, 30) : new(469, 298, 42, 31), new(-12.75f, -4))
            {
                From = Leafy ? SheetSource.Cursors : SheetSource.Cursors_1_6,
                Color = shadowColor,
                Flipped = Flipped,
            };
            yield return stump;
            yield return new(Top with { X = showMoss ? MossX : showAlternate ? AlternateTopX : 0 }, new(-16, -80))
            {
                Flipped = Flipped,
                Rotation = ShakeRotation,
                Pivot = new(24, 96),
            };
        }
    }
}
