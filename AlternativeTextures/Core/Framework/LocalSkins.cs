using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using StardewValley.Mods;

namespace AlternativeTextures.Framework;

/// Skins that only this player sees. They go before all Choices.
///
/// The game shares and saves modData, so these are only in memory, next to the modData they go before. They're gone when
/// the game makes a new object for the thing, and it's up to mods to set them again.
public static class LocalSkins
{
    sealed record Local(string Mod, TextureIdentifierWithoutSeason Texture, string Variation);

    /// By the key of its Choices: the mailbox is in the modData of its location
    static readonly ConditionalWeakTable<ModDataDictionary, Dictionary<string, List<Local>>> all = [];

    /// Most people have none, and this is asked for everything that's drawn
    static bool any = false;

    /// null takes it away. Of several mods, the last one goes first.
    public static void Set(IHasChoices thing, string mod, TextureIdentifierWithoutSeason? texture)
    {
        var locals = all.GetOrCreateValue(thing.ModData);
        var rest = locals.GetValueOrDefault(thing.ChoicesKey, []).Where(local => local.Mod != mod);
        locals[thing.ChoicesKey] = texture is null ? [.. rest] : [.. rest, new(mod, texture, texture.Variation.ToString())];
        any = true;
        thing.Refresh();
    }

    public static TextureIdentifierWithoutSeason? Get(IHasChoices thing) => First(thing.ModData, thing.ChoicesKey)?.Texture;

    static Local? First(ModDataDictionary modData, string key) =>
        any && all.TryGetValue(modData, out var locals) && locals.TryGetValue(key, out var list) && list.Count > 0 ? list[^1] : null;

    /// For drawing: what this player has to see, so don't read the modData itself for that. `of` is ".Mailbox" for the
    /// mailbox of a location.
    extension(ModDataDictionary modData)
    {
        public bool HasLocalSkin(string of = "") => First(modData, ModDataKeys.CHOICES + of) is not null;

        public bool HasShownSkin(string of = "") => modData.HasLocalSkin(of) || modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME + of);

        public string? GetShownName(string of = "") =>
            First(modData, ModDataKeys.CHOICES + of)?.Texture.LegacyId ?? modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME + of);

        public string? GetShownVariation(string of = "") =>
            First(modData, ModDataKeys.CHOICES + of)?.Variation ?? modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION + of);
    }
}
