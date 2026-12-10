using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dral.Sprites;

public static class Renderer
{
    /// <summary>
    /// Render into a new texture of <paramref name="width"/> x <paramref name="height"/>.
    /// The render targets and viewport that were bound before are restored afterwards
    /// (Stardew renders into its own target for zoom / UI scale, so resetting to the
    /// backbuffer makes the screen flash).
    /// </summary>
    public static Texture2D Render(GraphicsDevice gd, int width, int height, Action<SpriteBatch> render)
    {
        var previousTargets = gd.GetRenderTargets();
        var previousViewport = gd.Viewport;

        var renderTarget = new RenderTarget2D(gd, Math.Max(width, 1), Math.Max(height, 1));
        try
        {
            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Transparent);

            using var batch = new SpriteBatch(gd);
            render(batch);
        }
        catch
        {
            renderTarget.Dispose();
            throw;
        }
        finally
        {
            gd.SetRenderTargets(previousTargets);
            gd.Viewport = previousViewport;
        }
        return renderTarget;
    }
}

public static class ITextureExtensions
{
    extension(ISprite sprite)
    {
        /// Renders the whole visible sprite (rotations included, see <c>GetVisualBounds</c>)
        /// at scale 1, with the top-left of its visual bounds at (0, 0) of the texture.
        public Texture2D Flatten(GraphicsDevice graphicsDevice)
        {
            var visualBounds = sprite.GetVisualBounds();
            return Renderer.Render(
                graphicsDevice,
                visualBounds.Width,
                visualBounds.Height,
                (batch) =>
                {
                    batch.Begin();
                    sprite.Draw(
                        batch,
                        Vector2.Zero,
                        Color.White,
                        0f,
                        new(visualBounds.X, visualBounds.Y),
                        Vector2.One,
                        SpriteEffects.None,
                        0f
                    );
                    batch.End();
                }
            );
        }
    }
}
