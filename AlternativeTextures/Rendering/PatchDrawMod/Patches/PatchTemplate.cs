using System.Collections.Generic;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Mods;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches;

internal abstract class PatchTemplate
{
    public abstract void Apply(Harmony harmony);

    /// Because parsing for every draw is slow. Null is for what can't be parsed.
    private static readonly Dictionary<(string name, string variation), TextureIdentifierWithoutSeason?> parsed = [];
    private const int MaxParsed = 4096;

    private static TextureIdentifierWithoutSeason? Parse(string name, string variation)
    {
        if (parsed.TryGetValue((name, variation), out var known))
            return known;
        if (parsed.Count >= MaxParsed)
            parsed.Clear();
        return parsed[(name, variation)] = TextureIdentifierWithoutSeason.TryFromString(name, variation);
    }

    /// There's no location on the title screen and while loading
    private static Season CurrentSeason => Game1.currentLocation?.GetSeason() ?? Game1.season;

    /// Things are often drawn with sprites from other sheets too, like shadows
    protected static bool IsSheetOf(Item item, Texture2D sheet) => sheet == ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId).GetTexture();

    /// What this player has to see this thing with, or null when the game has to draw it
    protected static AlternativeTextureModel? SkinOf(IHaveModData thing) =>
        GetTextureForUse(thing.modData.GetShownName(), thing.modData.GetShownVariation());

    /// Crops keep their skin on the dirt, where the skin of the crop before it can still be
    protected static AlternativeTextureModel? SkinOfCrop(HoeDirt dirt) =>
        dirt.modData.HasShownSkin() ? GetTextureForUse(IPaintable.From(dirt)) : null;

    /// With `forModel`, it's the skin that the same pack has for that
    public static AlternativeTextureModel? GetTextureForUse(string? name, string? variation, ModelIdentifier? forModel = null) =>
        name is null || variation is null || Parse(name, variation) is not { } identifier ? null
        : forModel is null ? Find(identifier)
        : Find(identifier with { ForModel = forModel });

    public static AlternativeTextureModel? GetTextureForUse(IPaintable? paintable) => Find(paintable?.TextureIdentifier);

    private static AlternativeTextureModel? Find(TextureIdentifierWithoutSeason? identifier) =>
        identifier is null or { IsDefault: true } ? null : AlternativeTextures.textureManager.GetTexture(identifier.WithSeason(CurrentSeason));
}
