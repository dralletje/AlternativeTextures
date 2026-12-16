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
    public readonly Texture2D ErrorTexture = Function.Run(() =>
    {
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, 16, 16);
        texture.SetData(Enumerable.Repeat(Color.White, 16 * 16).ToArray());
        return texture;
    });

    private readonly ModelsByIdentifier textures = [];
    private readonly Dictionary<string, AlternativeTextureModel> legacyIdToModel = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, AlternativeTextureModel> texturePathToModel = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<ModelIdentifier, List<AlternativeTextureModel>> texturesByModel = [];

    public void AddAlternativeTexture(AlternativeTextureModel model)
    {
        textures.Add(model);
        if (!texturesByModel.TryGetValue(model.ForModel, out var ofModel))
            texturesByModel[model.ForModel] = ofModel = [];
        ofModel.Add(model);
        legacyIdToModel[model.LegacyId] = model;
        texturePathToModel[model.TexturePath] = model;
    }

    public IEnumerable<AlternativeTextureModel> GetAllTextures() => textures;

    public bool HasTexturesFor(ModelIdentifier modelIdentifier) => texturesByModel.ContainsKey(modelIdentifier);

    /// What a pack made this for: the id alone can't tell an item's name from its id
    public ModelIdentifier? ModelForLegacyId(string legacyId) => legacyIdToModel.GetValueOrNull(legacyId)?.ForModel;

    /// For all seasons: a texture that's for more than one season is in here once for each
    public IReadOnlyList<AlternativeTextureModel> GetTexturesForModel(ModelIdentifier modelIdentifier) =>
        texturesByModel.GetValueOrNull(modelIdentifier) ?? [];

    public List<AlternativeTextureModel> GetTexturesForModel(ModelIdentifier modelIdentifier, Season season) =>
        [.. GetTexturesForModel(modelIdentifier).Where(t => t.Season == season)];

    public AlternativeTextureModel? GetTexture(UniqueTextureIdentifier identifier) =>
        textures.TryGetValue(identifier, out var model) ? model : null;

    public AlternativeTextureModel? GetTextureForPath(string path) => texturePathToModel.GetValueOrNull(path);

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
