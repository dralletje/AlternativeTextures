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
        public Texture2D Flatten(GraphicsDevice graphicsDevice) =>
            Renderer.Render(
                graphicsDevice,
                sprite.Width,
                sprite.Height,
                (batch) =>
                {
                    var rectangle = new Rectangle(0, 0, sprite.Width, sprite.Height);
                    batch.Begin();
                    sprite.Draw(batch, rectangle);
                    batch.End();
                }
            );
    }
}
