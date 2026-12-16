using System;
using AlternativeTextures.Framework.Managers;
using StardewModdingAPI;

namespace AlternativeTextures.ContentPackLoaderMod;

public sealed class ContentPackException(string message) : Exception(message);

public sealed class ContentPackTextureException(string message) : Exception(message);

/// Fills the texture registry from the installed content packs, once the game has launched
class ContentPackLoaderMod(IModHelper Helper, TextureManager textureManager)
{
    public void Entry() => Helper.Events.GameLoop.GameLaunched += (_, _) => ContentPackLoaderAsync.Load(Helper, textureManager);
}
