using System;
using System.Collections.Generic;
using Dral.Extensions;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Tools;

namespace Dral.Stardew.CustomTools;

/// Lets items in Data/Tools (a GenericTool) handle their own button presses, see ICustomTool
public sealed class CustomTools(IModHelper helper)
{
    /// Static, because the patches have no other way to get to it
    static readonly Dictionary<string, Func<GenericTool, ICustomTool>> factories = [];
    static (Item? Item, ICustomTool? Tool, IDisposable? Started) held;

    /// The one in the player's hands
    public static ICustomTool? Current => held.Tool;

    public static bool IsCustom(Item? item) => item is not null && factories.ContainsKey(item.QualifiedItemId);

    sealed record Press(SButton Button, IEnumerator<bool> Routine);

    Press? press;

    public void Register(string qualifiedItemId, Func<GenericTool, ICustomTool> factory) => factories[qualifiedItemId] = factory;

    public void Start(Harmony harmony)
    {
        CustomToolPatches.Apply(harmony);

        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Input.ButtonReleased += OnButtonReleased;
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
            if (Game1.player.CurrentItem != held.Item)
                Hold(Game1.player.CurrentItem);
            ContinuePress();
        };
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Hold(null);
    }

    void Hold(Item? item)
    {
        EndPress();
        held.Started?.Dispose();

        var tool = item is GenericTool generic && factories.GetValueOrNull(item.QualifiedItemId) is { } create ? create(generic) : null;
        held = (item, tool, tool?.Start());
    }

    void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || e.IsOnHud || Current is not { } tool || tool.OnButton(e) is not { } routine)
            return;

        if (routine.MoveNext() && routine.Current)
        {
            EndPress();
            press = new(e.Button, routine);
        }
        else
        {
            routine.Dispose();
        }
    }

    void OnButtonReleased(object? sender, ButtonReleasedEventArgs e)
    {
        if (press?.Button == e.Button)
            EndPress();
    }

    void ContinuePress()
    {
        if (press is { } current && (!current.Routine.MoveNext() || !current.Routine.Current))
            EndPress();
    }

    void EndPress()
    {
        press?.Routine.Dispose();
        press = null;
    }
}

public static class ButtonPressedExtensions
{
    extension(ButtonPressedEventArgs e)
    {
        /// The player clicked the toolbar or such, which is up to the game
        public bool IsOnHud
        {
            get
            {
                /// A controller button never clicks it, wherever the (hidden) mouse pointer happens to rest
                if (e.Button.TryGetController(out _))
                    return false;
                var (x, y) = e.Cursor.ScreenPixels.ToPoint();
                foreach (var menu in Game1.onScreenMenus)
                    if (menu.isWithinBounds(x, y))
                        return true;
                return false;
            }
        }
    }
}
