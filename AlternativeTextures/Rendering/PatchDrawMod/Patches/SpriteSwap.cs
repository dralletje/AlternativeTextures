using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AlternativeTextures.PatchDrawMod.Patches;

/// What to draw instead of one of the game's sprites. Nothing, when the area is empty.
internal readonly record struct Sprite(Texture2D Texture, Rectangle Area)
{
    /// For art that isn't meant to get the color the game gives it
    public bool WithoutColor { get; init; }
}

/// Lets the game draw something itself, but with the sprites of its skin. Where they go, their color and what else there is
/// to see stays up to the game. `experiments/2026-12-16-draw-injection` compares this with copying the game's draw methods.
internal static class SpriteSwap
{
    /// Gets every sprite that the game draws for this thing. Null leaves it as it is: it's a shadow, or what's in a machine.
    public delegate Sprite? Find<in T>(T thing, Texture2D sheet, Rectangle area);

    static readonly List<Find<object>> finds = [];
    static readonly Dictionary<MethodBase, int> findOf = [];

    public static void In<T>(Harmony harmony, string method, Type[] parameters, Find<T> find)
        where T : class
    {
        var original = AccessTools.DeclaredMethod(typeof(T), method, parameters) ?? throw new MissingMethodException(typeof(T).Name, method);
        findOf[original] = finds.Count;
        finds.Add((thing, sheet, area) => find((T)thing, sheet, area));
        harmony.Patch(original, transpiler: new HarmonyMethod(typeof(SpriteSwap), nameof(Transpile)));
    }

    /// Every `batch.Draw(...)` becomes `SpriteSwap.Draw(batch, ..., this, which)`
    static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        foreach (var instruction in code)
        {
            if (instruction.operand is not MethodInfo { Name: nameof(SpriteBatch.Draw) } draw || draw.DeclaringType != typeof(SpriteBatch))
            {
                yield return instruction;
                continue;
            }
            Type[] parameters = [typeof(SpriteBatch), .. draw.GetParameters().Select(x => x.ParameterType), typeof(object), typeof(int)];
            var ours = AccessTools.DeclaredMethod(typeof(SpriteSwap), nameof(Draw), parameters) ?? throw new MissingMethodException($"SpriteSwap has nothing for {draw}");
            yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
            yield return new CodeInstruction(OpCodes.Ldc_I4, findOf[original]);
            yield return new CodeInstruction(OpCodes.Call, ours);
        }
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float depth, object thing, int which) =>
        Draw(batch, texture, position, source, color, rotation, origin, new Vector2(scale), effects, depth, thing, which);

    static void Draw(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth, object thing, int which)
    {
        if (source is { } area && finds[which](thing, texture, area) is { } sprite)
        {
            if (sprite.Area.IsEmpty)
                return;
            texture = sprite.Texture;
            source = sprite.Area;
            if (sprite.WithoutColor)
                color = Color.White * (color.A / 255f);
            /// Art that's bigger than the game's still stands in the same place
            origin += new Vector2((sprite.Area.Width - area.Width) / 2, sprite.Area.Height - area.Height);
        }
        batch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects, float depth, object thing, int which)
    {
        if (source is { } area && finds[which](thing, texture, area) is { } sprite)
        {
            if (sprite.Area.IsEmpty)
                return;
            texture = sprite.Texture;
            source = sprite.Area;
            if (sprite.WithoutColor)
                color = Color.White * (color.A / 255f);
        }
        batch.Draw(texture, destination, source, color, rotation, origin, effects, depth);
    }
}
