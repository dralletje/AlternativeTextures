using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework.Managers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using Object = StardewValley.Object;

namespace AlternativeTextures.Framework.Models;

/// Which frame of a skin to show when. Nothing is kept for the things that have the skin: it follows from the time, and
/// from where they are, so that not everything with the same skin moves at the same moment.
public class SkinAnimation
{
    readonly Steps idle;
    readonly Steps working;
    readonly bool inSync;

    public SkinAnimation(IReadOnlyList<AnimationModel> steps, bool inSync)
    {
        if (steps.FirstOrDefault(step => step.Frame < 0) is { } wrong)
            throw new ArgumentException($"Animation has a frame {wrong.Frame}, but they start at 0");

        this.inSync = inSync;
        idle = new(steps, FrameType.MachineActive);
        working = new(steps, FrameType.MachineIdle);
        FrameCount = steps.Max(step => step.Frame) + 1;
    }

    public int FrameCount { get; }

    public int FrameAt(double milliseconds, uint offset, bool isWorking) =>
        (isWorking ? working : idle).FrameAt(milliseconds, inSync ? 0 : offset);

    sealed class Steps
    {
        readonly (int frame, int until)[] steps;
        readonly int total;

        public Steps(IReadOnlyList<AnimationModel> all, FrameType except)
        {
            var mine = all.Where(step => step.Type != except).ToList();
            /// A pack can have frames for just one of the two
            if (mine.Count == 0)
                mine = [all[0]];
            var until = 0;
            steps = [.. mine.Select(step => (step.Frame, until += Math.Max(1, step.Duration)))];
            total = until;
        }

        public int FrameAt(double milliseconds, uint offset)
        {
            var now = (milliseconds + (offset % (uint)total)) % total;
            foreach (var (frame, until) in steps)
                if (now < until)
                    return frame;
            return steps[^1].frame;
        }
    }
}

/// Every frame gets a texture of its own, which looks just like the one of a skin without animation. So what draws things
/// only has to ask for the texture here, and doesn't need to know about frames.
static class SkinFrames
{
    extension(AlternativeTextureModel skin)
    {
        /// What to draw this thing with right now. It's always the same one when the skin has no animation.
        public Texture2D TextureFor(object? thing) =>
            skin.Animation is { } animation ? skin.GetFrame(skin.AreaOf(FrameFor(animation, thing), thing)) : skin.UsableTexture();

        /// Like TextureFor, for what the game loads by name
        public string TexturePathFor(object? thing) =>
            skin.Animation is { } animation ? skin.GetFramePath(FrameFor(animation, thing)) : skin.TexturePath;

        /// 0 for skins without animation
        public int CurrentFrame(object? thing) => skin.Animation is { } animation ? FrameFor(animation, thing) : 0;

        /// Frames are next to each other in the image
        internal Rectangle AreaOf(int frame, object? thing)
        {
            var (width, height) = (skin.TextureRaw.Width, skin.TextureRaw.Height);
            var area = thing switch
            {
                /// The Auto-Petter has three sprites (icon, body and hand), and each next frame only has the last two
                Object { QualifiedItemId: "(BC)272" } => new Rectangle(frame * 32, 0, 48, height),

                /// The body, and five of the lid
                Chest => new(frame * skin.TextureWidth * 6, 0, skin.TextureWidth * 6, height),

                /// These have more sprites than the one, for which packs used the frames after it
                CrabPot => new(frame * skin.TextureWidth, 0, width - (frame * skin.TextureWidth), height),
                Furniture furniture and not (BedFurniture or FishTankFurniture) =>
                    new(frame * furniture.sourceRect.Width, 0, width - (frame * furniture.sourceRect.Width), height),

                Object { QualifiedItemId: not "(O)590" } and not (Fence or Torch or WoodChipper or IndoorPot or Phone or Furniture) =>
                    new(frame * skin.TextureWidth, 0, skin.TextureWidth, height),

                /// Everything that packs couldn't animate before: the image is as wide as all the frames
                _ => new(frame * (width / skin.Animation!.FrameCount), 0, width / skin.Animation!.FrameCount, height),
            };

            if (area.Width > 0 && area.Right <= width)
                return area;
            if (frame == 0)
                return new(0, 0, width, height);

            Monitor.LogOnce($"{skin.LegacyIdWithVariant} has an animation with frame {frame}, but its image isn't wide enough for that", StardewModdingAPI.LogLevel.Warn);
            return skin.AreaOf(0, thing);
        }
    }

    static int FrameFor(SkinAnimation animation, object? thing) =>
        animation.FrameAt(
            Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0,
            OffsetOf(thing),
            isWorking: thing is Object { MinutesUntilReady: > 0 }
        );

    /// The same for all players. Things that stand still have it from their tile, and creatures from who they are.
    internal static uint OffsetOf(object? thing) =>
        thing switch
        {
            Object placed => Scramble(placed.TileLocation),
            TerrainFeature feature => Scramble(feature.Tile),
            Building building => Scramble(new Vector2(building.tileX.Value, building.tileY.Value)),
            FarmAnimal animal => Scramble((uint)animal.myID.Value),
            Character character => Scramble((uint)Game1.hash.GetDeterministicHashCode(character.Name ?? "")),
            _ => 0,
        };

    static uint Scramble(Vector2 tile) => Scramble(((uint)(int)tile.X * 73856093) ^ ((uint)(int)tile.Y * 19349663));

    /// Without this, neighbours would be just a bit apart, and it'd look like a wave
    static uint Scramble(uint value)
    {
        value = (value ^ (value >> 16)) * 0x85ebca6b;
        value = (value ^ (value >> 13)) * 0xc2b2ae35;
        return value ^ (value >> 16);
    }
}
