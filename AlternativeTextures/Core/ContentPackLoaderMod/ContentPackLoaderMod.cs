using System;
using AlternativeTextures.Framework.Managers;
using Incubator;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace AlternativeTextures.ContentPackLoaderMod;

public sealed class ContentPackException(string message) : Exception(message);

public sealed class ContentPackTextureException(string message) : Exception(message);

/// Fills the texture registry from the installed content packs, once the game has launched
class ContentPackLoaderMod(IModHelper Helper, TextureManager textureManager)
{
    public IDisposable? Entry()
    {
        Helper.Events.GameLoop.GameLaunched += this.Load;

        return new ActionDisposable(() =>
        {
            Helper.Events.GameLoop.GameLaunched -= this.Load;
        });
    }

    public void Load(object? sender, GameLaunchedEventArgs e)
    {
        ContentPackLoaderAsync.Load(Helper, textureManager);
    }
}
