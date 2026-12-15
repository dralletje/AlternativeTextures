using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App;
using AlternativeTextures.CustomToolMod;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using AlternativeTextures.PatchDrawMod;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace AlternativeTextures;

/// The mod. Its parts are separate projects (Core, Rendering, Tools), merged into this assembly when it's built.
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
        new InGameTests.TestRunner(Helper, Monitor).Start();
#endif

        Helper.Events.GameLoop.UpdateTicking += (sender, input) =>
        {
            if (Game1.options is { } options && Game2.SnappyMenus.Value != options.SnappyMenus)
            {
                Game2.SnappyMenus.Value = options.SnappyMenus;
            }
        };

        /// Menus replaced via `Game1.activeClickableMenu = ...` get no exit callback,
        /// so release their signal subscriptions here.
        Helper.Events.Display.MenuChanged += (sender, e) =>
        {
            if (e.OldMenu is App.UI.LayoutMenu oldMenu && !ReferenceEquals(e.OldMenu, e.NewMenu))
            {
                oldMenu.DisposeRenderWatcher();
            }
        };

        Helper.Events.Content.AssetRequested += OnContentAssetRequested;

        var customTools = new CustomToolMod.CustomToolMod(helper, Monitor, ModManifest);
        customTools.Entry();
        new ContentPackLoaderMod.ContentPackLoaderMod(helper, textureManager).Entry();
        new PatchDrawMod.PatchDrawMod(helper, Monitor, ModManifest).Entry();
        new App.App(helper, Monitor, ModManifest, customTools).Entry();
    }

    public override object GetApi() => new AlternativeTexturesApi();

    private void OnContentAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.DataType == typeof(Texture2D))
        {
            var asset = e.Name;
            if (textureManager.GetTextureForPath(asset.Name) is { } textureModel)
            {
                e.LoadFrom(() => textureModel.CreateTexture(), AssetLoadPriority.Exclusive);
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
