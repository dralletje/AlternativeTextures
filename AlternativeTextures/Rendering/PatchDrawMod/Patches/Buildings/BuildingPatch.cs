using System;
using System.Linq;
using System.Runtime.CompilerServices;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;

namespace AlternativeTextures.PatchDrawMod.Patches.Buildings;

internal class BuildingPatch : PatchTemplate
{
    public override void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(Building), nameof(Building.Update), [typeof(GameTime)]),
            postfix: new HarmonyMethod(GetType(), nameof(UpdatePostfix))
        );
        harmony.Patch(
            AccessTools.Method(typeof(Building), nameof(Building.resetTexture), null),
            prefix: new HarmonyMethod(GetType(), nameof(ResetTexturePrefix))
        );
        harmony.Patch(
            AccessTools.Method(typeof(Building), nameof(Building.getSourceRect), null),
            postfix: new HarmonyMethod(GetType(), nameof(GetSourceRectPostfix))
        );
        harmony.Patch(
            AccessTools.Method(typeof(Building), nameof(Building.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    /// What a building looked like when it made the texture it has now
    private static readonly ConditionalWeakTable<Building, Look> madeFor = [];

    private sealed record Look(AlternativeTextureModel? Skin, int Frame);

    private static Look LookOf(Building building) => SkinOf(building) is { } skin ? new(skin, skin.CurrentFrame(building)) : new(null, 0);

    /// The saved name is what it was when it got its skin. An upgraded one gets the skin that the same pack has for what it
    /// is now. See PaintableFromModData.FollowsModel: this is the same without parsing the name all the time.
    private static AlternativeTextureModel? SkinOf(Building building) =>
        building.modData.GetShownName() is { } name
            ? GetTextureForUse(name, building.modData.GetShownVariation(), ModelIdentifier.From(building))
            : null;

    /// Another player changed it, it's another season, it was upgraded, or it has an animation
    private static void UpdatePostfix(Building __instance, GameTime time)
    {
        if (madeFor.TryGetValue(__instance, out var made) && made != LookOf(__instance))
            __instance.resetTexture();
    }

    internal static bool ResetTexturePrefix(Building __instance)
    {
        var look = LookOf(__instance);
        madeFor.AddOrUpdate(__instance, look);
        if (look.Skin is not { } skin)
            return true;

        __instance.texture = new Lazy<Texture2D>(() => BuildingPaint.TextureFor(__instance, skin));
        return false;
    }

    private static void GetSourceRectPostfix(Building __instance, ref Rectangle __result)
    {
        if (SkinOf(__instance) is null)
            return;

        __result.Location = __instance.GetData()?.SourceRect.Location ?? Point.Zero;
        /// The broken one is above the greenhouse
        if (__instance.buildingType.Value == "Greenhouse" && Game1.getFarm() is { greenhouseUnlocked.Value: false })
            __result.Y -= __instance.GetData()?.SourceRect.Height ?? 0;
    }

    /// The mailbox is a layer of the farmhouse, in data that's shared by all of them. So this sets it for each draw, also
    /// back to normal, and whether the farmhouse itself has a skin doesn't matter.
    private static void SetMailboxTexture(Building farmhouse)
    {
        if (
            farmhouse.GetData()?.DrawLayers?.FirstOrDefault(layer => layer.Id == "Default_Mailbox") is not { } layer
            || farmhouse.GetParentLocation() is not { } location
        )
            return;

        if (GetTextureForUse(location.modData.GetShownName(".Mailbox"), location.modData.GetShownVariation(".Mailbox")) is { } skin)
            layer.Texture = skin.TexturePathFor(null);
        /// Only what we put there: another mod can have changed it
        else if (layer.Texture?.StartsWith(AlternativeTextures.TEXTURE_TOKEN_HEADER) is true)
            layer.Texture = "Buildings\\Mailbox";
    }

    private static void DrawPrefix(Building __instance)
    {
        if (__instance.buildingType.Value == "Farmhouse")
            SetMailboxTexture(__instance);
    }
}
