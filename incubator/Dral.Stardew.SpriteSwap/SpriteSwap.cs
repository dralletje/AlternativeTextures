using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Stardew;

/// What to draw instead of one of the game's sprites. Nothing, when the area is empty.
public readonly record struct SwappedSprite(Texture2D Texture, Rectangle Area)
{
    /// For art that isn't meant to get the color the game gives it
    public bool WithoutColor { get; init; }
}

/// Lets the game draw something itself, with other sprites. Where they go and in which color stays up to the game.
public static class SpriteSwap
{
    /// Gets every sprite that the game draws for this thing. Null leaves it as it is: a shadow, or what's in a machine.
    public delegate SwappedSprite? Find<in T>(T thing, Texture2D sheet, Rectangle area);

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
        var before = source;
        if (!Swap(ref texture, ref source, ref color, thing, which))
            return;
        /// Art that's bigger than the game's still stands in the same place
        if (before is { } old && source is { } now)
            origin += new Vector2((now.Width - old.Width) / 2, now.Height - old.Height);
        batch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
    }

    static void Draw(SpriteBatch batch, Texture2D texture, Rectangle destination, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effects, float depth, object thing, int which)
    {
        if (Swap(ref texture, ref source, ref color, thing, which))
            batch.Draw(texture, destination, source, color, rotation, origin, effects, depth);
    }

    /// False when there's nothing to draw
    static bool Swap(ref Texture2D texture, ref Rectangle? source, ref Color color, object thing, int which)
    {
        if (source is not { } area || finds[which](thing, texture, area) is not { } sprite)
            return true;
        texture = sprite.Texture;
        source = sprite.Area;
        if (sprite.WithoutColor)
            color = Color.White * (color.A / 255f);
        return !sprite.Area.IsEmpty;
    }
}
