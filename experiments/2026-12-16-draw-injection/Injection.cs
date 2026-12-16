#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using Object = StardewValley.Object;

namespace AlternativeTextures.InGameTests.Tests;

/// Lets the game draw, and swaps the texture in its draw calls. Every `batch.Draw(...)` in the methods below becomes
/// `Injection.Draw(batch, ..., this)`.
static class Injection
{
    static readonly Harmony harmony = new("PeacefulEnd.AlternativeTextures.Experiment.Injection");

    static readonly Type[] XY = [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)];
    static readonly Type[] JustBatch = [typeof(SpriteBatch)];

    static IEnumerable<MethodBase> Methods() =>
        [
            .. new[] { typeof(Object), typeof(Fence), typeof(Torch), typeof(Chest), typeof(CrabPot), typeof(IndoorPot), typeof(Phone), typeof(WoodChipper), typeof(Furniture), typeof(BedFurniture), typeof(FishTankFurniture), typeof(RandomizedPlantFurniture) }
                .Select(type => AccessTools.DeclaredMethod(type, "draw", XY)),
            .. new[] { typeof(GiantCrop), typeof(ResourceClump), typeof(Grass), typeof(Bush), typeof(FruitTree) }.Select(type => AccessTools.DeclaredMethod(type, "draw", JustBatch)),
            AccessTools.DeclaredMethod(typeof(Crop), "draw", [typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float)]),
            AccessTools.DeclaredMethod(typeof(Crop), "drawWithOffset", [typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float), typeof(Vector2)]),
        ];

    /// Also takes away the mod's own draw patches of those methods. Returns how many calls each method has.
    public static Dictionary<string, int> Install()
    {
        Dictionary<string, int> calls = [];
        foreach (var method in Methods())
        {
            harmony.Unpatch(method, HarmonyPatchType.Prefix, AlternativeTextures.MOD_ID);
            Calls = 0;
            harmony.Patch(method, transpiler: new HarmonyMethod(typeof(Injection), nameof(Transpile)));
            calls[$"{method.DeclaringType!.Name}.{method.Name}"] = Calls;
        }
        return calls;
    }

    static int Calls;

    static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> code)
    {
        foreach (var instruction in code)
        {
            if (instruction.operand is MethodInfo { Name: "Draw" } method && method.DeclaringType == typeof(SpriteBatch))
            {
                Type[] parameters = [typeof(SpriteBatch), .. method.GetParameters().Select(x => x.ParameterType), typeof(object)];
                var ours = AccessTools.DeclaredMethod(typeof(Injection), nameof(Draw), parameters) ?? throw new MissingMethodException(method.ToString());
                yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
                yield return new CodeInstruction(OpCodes.Call, ours);
                Calls++;
            }
            else
                yield return instruction;
        }
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float depth, object thing)
    {
        Swap(thing, ref texture, ref source);
        batch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth, object thing)
    {
        Swap(thing, ref texture, ref source);
        batch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects, float depth, object thing)
    {
        Swap(thing, ref texture, ref source);
        batch.Draw(texture, destination, source, color, rotation, origin, effects, depth);
    }

    static void Swap(object thing, ref Texture2D texture, ref Rectangle? source)
    {
        if (source is not { } area || SkinOf(thing) is not { } skin || PlaceInSkin(thing, skin, texture, area) is not { } place)
            return;
        texture = skin.TextureFor(thing is Crop crop ? crop.Dirt : thing);
        source = place;
    }

    static AlternativeTextureModel? SkinOf(object thing) =>
        thing switch
        {
            /// The game knows the dirt of a crop by now, so there's no need to look for what's on its tile
            Crop { Dirt: { } dirt } => dirt.modData.HasShownSkin() ? PatchTemplate.GetTextureForUse(IPaintable.From(dirt)) : null,
            IHaveModData { modData: var modData } => PatchTemplate.GetTextureForUse(modData.GetShownName(), modData.GetShownVariation()),
            _ => null,
        };

    /// Where in the skin that sprite is, or null when the sprite is of something else (a shadow, what's in it)
    static Rectangle? PlaceInSkin(object thing, AlternativeTextureModel skin, Texture2D sheet, Rectangle area)
    {
        switch (thing)
        {
            case Fence fence:
                return sheet != fence.fenceTexture.Value ? null
                    : fence.isGate.Value && area.Y >= 128 ? area with { Y = area.Y - 128 }
                    : area;

            case Furniture furniture:
                var start = furniture.defaultSourceRect.Value;
                if (sheet == ItemRegistry.GetDataOrErrorItem(furniture.QualifiedItemId).GetTexture())
                    return area with { X = area.X - start.X, Y = area.Y - start.Y };
                /// What's in front of someone who sits on it
                return sheet.Name?.EndsWith("Front") is true ? area with { X = area.X - start.X, Y = skin.TextureHeight / 2 } : null;

            case Object { QualifiedItemId: "(O)590" }:
                return sheet == Game1.mouseCursors && area.X >= 368 ? area with { X = area.X - 368, Y = 0 } : null;
            case Object { QualifiedItemId: "(O)SeedSpot" }:
                return sheet == Game1.mouseCursors_1_6 ? area with { X = area.X - 160, Y = 0 } : null;
            /// The game has this one between the objects, and packs next to the loom
            case Object { QualifiedItemId: "(BC)17" } when sheet == Game1.objectSpriteSheet && area.Location == new Point(48, 288):
                return new(32, 0, 16, 16);
            case Object item:
                var data = ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId);
                /// The ash of a torch is on the same sheet
                if (sheet != data.GetTexture() || area.Width == 1)
                    return null;
                var height = item.bigCraftable.Value ? 32 : 16;
                var index = (area.Y / height * (sheet.Width / 16)) + (area.X / 16) - data.SpriteIndex;
                /// What a crab pot caught can be right next to it on the sheet
                if (item is CrabPot && index > 4)
                    return null;
                return index >= 0 && index * 16 < skin.TextureRaw.Width ? area with { X = (index * 16) + (area.X % 16), Y = area.Y % height } : null;

            case GiantCrop giant:
                return giant.GetData() is { TexturePosition: var corner } ? area with { X = area.X - corner.X, Y = area.Y - corner.Y } : null;
            case ResourceClump:
                return area with { X = 0, Y = 0 };
            case Grass grass:
                return sheet == grass.texture.Value ? area with { X = 0, Y = 0 } : null;
            case FruitTree tree:
                return sheet == tree.texture ? area with { Y = area.Y % 80 } : null;
            case Bush bush:
                return sheet != Bush.texture.Value ? null
                    : bush.size.Value == Bush.greenTeaBush ? area with { X = area.X % 64, Y = 0 }
                    : area with { X = bush.tileSheetOffset.Value == 1 && bush.inBloom() ? 32 : 0, Y = 0 };
            case Crop crop:
                return crop.dead.Value ? null
                    : crop.forageCrop.Value ? area with { X = 0, Y = 0 }
                    : sheet == crop.DrawnCropTexture ? area with { X = area.X % 128, Y = area.Y % 32 }
                    : null;
        }
        return null;
    }
}
#endif
