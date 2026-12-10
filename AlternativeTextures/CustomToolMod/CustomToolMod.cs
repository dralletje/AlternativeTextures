using System;
using System.Collections.Generic;
using AlternativeTextures.MetaFramework;
using AlternativeTextures.Stardew;
using HarmonyLib;
using Incubator;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Tools;

namespace AlternativeTextures.CustomToolMod;

interface ICustomToolMod
{
    public void Register(string toolId, Func<GenericTool, ICustomTool> factory);
}

record CustomToolCache
{
    public Item? Item { get; init; }
    public ICustomTool? Tool { get; init; }
    public IDisposable? Disposable { get; init; }
}

/// This sucks, but not sure there is another way
/// to get stuff "on to" the patches
static class CustomToolGlobal
{
    static internal CustomToolCache currentCustomToolCache = new();
    static public ICustomTool? Current
    {
        get { return currentCustomToolCache.Tool; }
    }
}

public class CustomToolMod<TParent>(DralModContext<TParent, CustomToolMod<TParent>> context) : DralMod, ICustomToolMod
{
    IModHelper Helper = context.Helper;
    IMonitor Monitor = context.Monitor;

    private Dictionary<string, Func<GenericTool, ICustomTool>> registeredTools = [];

    public void Register(string toolId, Func<GenericTool, ICustomTool> factory)
    {
        registeredTools[toolId] = factory;
    }

    public override IDisposable? Entry()
    {
        var harmony = new Harmony(context.ModManifest.UniqueID);
        harmony.CreateClassProcessor(typeof(DrawMouseCursorPatch)).Patch();

        Helper.Events.GameLoop.UpdateTicked += OnTickUpdateCurrentTool;

        Helper.Events.Input.ButtonPressed += OnButtonPressed;
        Helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        Helper.Events.Input.ButtonReleased += OnButtonReleased;
        Helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;

        return new ActionDisposable(() =>
        {
            Helper.Events.GameLoop.UpdateTicked -= OnTickUpdateCurrentTool;

            Helper.Events.Input.ButtonPressed -= OnButtonPressed;
            Helper.Events.GameLoop.UpdateTicked -= OnUpdateTicked;
            Helper.Events.Input.ButtonReleased -= OnButtonReleased;
            Helper.Events.GameLoop.ReturnedToTitle -= OnReturnedToTitle;

            ClearPressRoutine();
            CustomToolGlobal.currentCustomToolCache.Disposable?.Dispose();
            CustomToolGlobal.currentCustomToolCache = new();
        });
    }

    static public ICustomTool? Current => CustomToolGlobal.Current;

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        ClearPressRoutine();
        CustomToolGlobal.currentCustomToolCache.Disposable?.Dispose();
        CustomToolGlobal.currentCustomToolCache = new();
    }

    private void OnTickUpdateCurrentTool(object? sender, UpdateTickedEventArgs e)
    {
        if (Game1.player.CurrentItem != CustomToolGlobal.currentCustomToolCache.Item)
        {
            ClearPressRoutine();
            CustomToolGlobal.currentCustomToolCache.Disposable?.Dispose();

            if (
                Game1.player.CurrentTool is GenericTool currentTool
                && registeredTools.GetValueOrNull(currentTool.QualifiedItemId) is { } toolFactory
            )
            {
                var nextCustomTool = toolFactory(currentTool);
                CustomToolGlobal.currentCustomToolCache = new()
                {
                    Item = currentTool,
                    Tool = nextCustomTool,
                    Disposable = nextCustomTool?.Start(),
                };
            }
            else
            {
                CustomToolGlobal.currentCustomToolCache = new()
                {
                    Item = Game1.player.CurrentItem,
                    Tool = null,
                    Disposable = null,
                };
            }
        }
    }

    //////////////////////////////////////

    record PressRoutine(ICustomTool Tool, SButton Button, IEnumerator<bool> Routine) { }

    private PressRoutine? currentPressRoutine;

    private void ClearPressRoutine()
    {
        currentPressRoutine?.Routine.Dispose();
        currentPressRoutine = null;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree)
            return;
        if (e.IsMenuPress)
            return;

        if (Current is { } tool)
        {
            if (tool.OnButton(e) is { } routine && routine.MoveNext())
            {
                // Helper.Input.Suppress(e.Button);

                if (routine.Current)
                {
                    /// Wants to continue receiving events
                    ClearPressRoutine();
                    this.currentPressRoutine = new PressRoutine(tool, e.Button, routine);
                }
                else
                {
                    /// Is fine with what it has, Dispose just in case
                    routine.Dispose();
                }
            }
        }
    }

    private void OnButtonReleased(object? sender, ButtonReleasedEventArgs e)
    {
        if (Current is { } tool)
        {
            if (this.currentPressRoutine is { } routine && routine.Button == e.Button && routine.Tool == tool)
            {
                ClearPressRoutine();
            }
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.currentPressRoutine is not { } routine)
            return;

        if (routine.Tool != Current)
        {
            /// Active tool changed while the routine was running
            ClearPressRoutine();
            return;
        }

        if (!routine.Routine.MoveNext() || !routine.Routine.Current)
        {
            /// Routine finished or doesn't want further events
            ClearPressRoutine();
        }
    }
}
