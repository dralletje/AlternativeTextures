using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using AlternativeTextures.PatchDrawMod;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace AlternativeTextures;

/// The mod. Its parts are separate projects (Core, Rendering), merged into this assembly when it's built.
/// What they share (IDs, the texture registry) is in Core/Shared.cs. Each part gets what it needs from here.
public class ModEntry : Mod
{
    TextureManager textureManager => AlternativeTextures.textureManager;

    public override void Entry(IModHelper helper)
    {
        global::AlternativeTextures.Monitor.monitor = Monitor;
        global::AlternativeTextures.ModHelper.shared = helper;

        AlternativeTextures.textureManager = new(helper);

#if DEBUG
        new DebugCommands(Helper, Monitor).Register();
#endif
#if INGAME_TESTS
        new InGameTests.TestRunner(Helper, Monitor, InGameTests.AllTests.Get(Helper.ModRegistry), next: InGameTests.TwoPlayers.Enabled ? null : "dralletje.AlternativeTexturesPaintTools").Start();
        if (InGameTests.TwoPlayers.Enabled)
            new InGameTests.TwoPlayers(Helper, Monitor, typeof(InGameTests.Tests.GuestSide)).Start();
#endif

        Helper.Events.Content.AssetRequested += OnContentAssetRequested;

        Choices.IsModLoaded = IsModLoaded;
        Helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            if (Context.IsMainPlayer)
                Choices.ShowWhatCountsEverywhere();
        };
        Helper.Events.GameLoop.UpdateTicked += (_, _) => Choices.LookAgain();

        new ContentPackLoaderMod.ContentPackLoaderMod(helper, textureManager).Entry();
        new PatchDrawMod.PatchDrawMod(helper, Monitor, ModManifest).Entry();
    }

    public override object GetApi(IModInfo mod) => new AlternativeTexturesApi(mod.Manifest.UniqueID);

    /// In multiplayer, a mod that any of the players has, so everyone sees the same
    bool IsModLoaded(string id) =>
        Helper.ModRegistry.IsLoaded(id)
        || (Context.IsWorldReady && Helper.Multiplayer.GetConnectedPlayers().Any(player => player.HasSmapi && player.GetMod(id) is not null));

    private void OnContentAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.DataType == typeof(Texture2D))
        {
            var asset = e.Name;
            if (textureManager.GetTextureForPath(asset.Name) is { } textureModel)
            {
                e.LoadFrom(() => textureModel.CreateTexture(textureModel.TextureRaw), AssetLoadPriority.Exclusive);
            }
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/AdditionalWallpaperFlooring"))
        {
            e.Edit(asset =>
            {
                var moddedDecorations = asset.GetData<List<ModWallpaperOrFlooring>>();

                foreach (
                    var textureModel in textureManager
                        .GetAllTextures()
                        .Where(t =>
                            t.ForModel.Type is TextureType.Decoration
                            && !moddedDecorations.Any(d =>
                                d.Id == DecorationIdHelper.ToString(t.UniqueIdentifierWithoutSeason)
                            )
                        )
                )
                {
                    var texture = textureModel.TexturePath;
                    var decoration = new ModWallpaperOrFlooring()
                    {
                        Id = DecorationIdHelper.ToString(textureModel.UniqueIdentifierWithoutSeason),
                        Texture = texture,
                        IsFlooring = textureModel.ForModel == ModelIdentifier.Floor,
                        Count = 1,
                    };

                    moddedDecorations.Add(decoration);
                }
            });
        }
    }
}
