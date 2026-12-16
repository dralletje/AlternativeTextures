#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.InGameTests;

/// One sprite, as it was given to the SpriteBatch
record DrawnSprite(Texture2D Texture, Vector2 Position, Vector2 Scale, Rectangle Source, Color Color, float Rotation, Vector2 Origin, SpriteEffects Effects, float Depth)
{
    /// Everything but the texture and what's cut from it
    public string Placement => string.Create(CultureInfo.InvariantCulture, $"at {Position.X:0.#},{Position.Y:0.#} x{Scale.X:0.##},{Scale.Y:0.##} origin {Origin.X},{Origin.Y} rotated {Rotation:0.###} {Effects} {Color} depth {Depth:0.00000}");
    public override string ToString() => $"{Texture.Name} {Source} {Placement}";
}

/// What something draws, without looking at the screen
static class DrawRecorder
{
    static readonly Harmony harmony = new("PeacefulEnd.AlternativeTextures.InGameTests.DrawRecorder");
    static List<DrawnSprite>? sprites;

    public static List<DrawnSprite> Record(Action<SpriteBatch> draw)
    {
        /// The overload with a float for the scale goes to the first one
        Patch([typeof(Texture2D), typeof(Vector2), typeof(Rectangle?), typeof(Color), typeof(float), typeof(Vector2), typeof(Vector2), typeof(SpriteEffects), typeof(float)], nameof(OnDraw));
        Patch([typeof(Texture2D), typeof(Rectangle), typeof(Rectangle?), typeof(Color), typeof(float), typeof(Vector2), typeof(SpriteEffects), typeof(float)], nameof(OnDrawInto));

        sprites = [];
        using var batch = new SpriteBatch(Game1.graphics.GraphicsDevice);
        batch.Begin();
        try
        {
            draw(batch);
            return sprites;
        }
        finally
        {
            batch.End();
            sprites = null;
            harmony.UnpatchAll(harmony.Id);
        }
    }

    static void Patch(Type[] overload, string prefix) =>
        harmony.Patch(AccessTools.Method(typeof(SpriteBatch), nameof(SpriteBatch.Draw), overload), prefix: new HarmonyMethod(typeof(DrawRecorder), prefix));

    static void OnDraw(Texture2D texture, Vector2 position, Rectangle? sourceRectangle, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float layerDepth) =>
        sprites?.Add(new(texture, position, scale, sourceRectangle ?? texture.Bounds, color, rotation, origin, effects, layerDepth));

    static void OnDrawInto(Texture2D texture, Rectangle destinationRectangle, Rectangle? sourceRectangle, Color color, float rotation, Vector2 origin, SpriteEffects effects, float layerDepth)
    {
        var source = sourceRectangle ?? texture.Bounds;
        var scale = new Vector2(destinationRectangle.Width / (float)source.Width, destinationRectangle.Height / (float)source.Height);
        sprites?.Add(new(texture, destinationRectangle.Location.ToVector2(), scale, source, color, rotation, origin, effects, layerDepth));
    }
}
#endif
