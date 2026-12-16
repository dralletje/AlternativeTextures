using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.Framework.Managers;

internal class ModelsByIdentifier : KeyedCollection<UniqueTextureIdentifier, AlternativeTextureModel>
{
    protected override UniqueTextureIdentifier GetKeyForItem(AlternativeTextureModel item) => item.UniqueIdentifier;
}

internal class TextureManager(IModHelper helper)
{
    public readonly Texture2D ErrorTexture = Function.Run<Texture2D>(() =>
    {
        var ErrorTexture = new Texture2D(Game1.graphics.GraphicsDevice, 16, 16);
        Color[] data = new Color[16 * 16];
        for (var i = 0; i < data.Length; i++)
        {
            data[i] = Color.White;
        }
        ErrorTexture.SetData(Enumerable.Repeat(Color.White, 16 * 16).ToArray());
        return ErrorTexture;
    });

    private ModelsByIdentifier textures = [];
    private Dictionary<string, AlternativeTextureModel> legacyIdToModel = [with(StringComparer.OrdinalIgnoreCase)];
    private Dictionary<string, AlternativeTextureModel> texturePathToModel = [with(StringComparer.OrdinalIgnoreCase)];
    private Dictionary<ModelIdentifier, List<AlternativeTextureModel>> texturesByModel = [];

    public void AddAlternativeTexture(AlternativeTextureModel model)
    {
        textures.Add(model);
        if (!texturesByModel.TryGetValue(model.ForModel, out var ofModel))
            texturesByModel[model.ForModel] = ofModel = [];
        ofModel.Add(model);
        legacyIdToModel[model.LegacyId] = model;
        texturePathToModel[model.TexturePath] = model;
    }

    public IEnumerable<AlternativeTextureModel> GetAllTextures()
    {
        return textures;
    }

    [Obsolete("Use .GetTexture(identifier)")]
    public AlternativeTextureModel? GetSpecificTextureModel(string textureId)
    {
        return legacyIdToModel.GetValueOrNull(textureId);
    }

    public bool HasTexturesFor(ModelIdentifier modelIdentifier) => texturesByModel.ContainsKey(modelIdentifier);

    /// The model a legacy id (`{owner}.{Type}_{name or id}`, no season) was loaded for.
    /// The string itself can't tell an item name from an item id, so this is how we find out.
    public ModelIdentifier? ModelForLegacyId(string legacyId) => legacyIdToModel.GetValueOrNull(legacyId)?.ForModel;

    /// For all seasons: a texture that's for more than one season is in here once for each
    public IReadOnlyList<AlternativeTextureModel> GetTexturesForModel(ModelIdentifier modelIdentifier) =>
        texturesByModel.GetValueOrNull(modelIdentifier) ?? [];

    public List<AlternativeTextureModel> GetTexturesForModel(ModelIdentifier modelIdentifier, Season season) =>
        [.. GetTexturesForModel(modelIdentifier).Where(t => t.Season == season)];

    public AlternativeTextureModel? GetTexture(UniqueTextureIdentifier identifier)
    {
        return textures.TryGetValue(identifier, out var model) ? model : null;
    }

    public AlternativeTextureModel? GetTextureForPath(string path)
    {
        return texturePathToModel.GetValueOrNull(path);
    }

    /// Also for the frames of an animation, see AlternativeTextureModel.GetFramePath
    public Func<Texture2D>? GetLoaderForPath(string path)
    {
        if (!path.StartsWith(AlternativeTextures.TEXTURE_TOKEN_HEADER, StringComparison.OrdinalIgnoreCase))
            return null;
        if (GetTextureForPath(path) is { } skin)
            return () => skin.CreateTexture(skin.TextureRaw);

        var slash = path.LastIndexOf('/');
        return int.TryParse(path[(slash + 1)..], out var frame) && GetTextureForPath(path[..slash]) is { Animation: not null } animated
            ? () => animated.CreateFrame(animated.AreaOf(frame, null))
            : null;
    }
}
