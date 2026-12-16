using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI.Events;

namespace Dral.Stardew.CustomTools;

/// What a tool does while the player holds it
public interface ICustomTool
{
    /// The player starts holding it. Disposed when they stop.
    public IDisposable? Start() => null;

    /// Draw your own cursor and return true, or false for the game's
    public bool DrawMouseCursor(SpriteBatch spriteBatch) => false;

    /// Runs up to the first `yield return` at once. After `true` it goes on every tick, for as long as the button is down.
    public IEnumerator<bool>? OnButton(ButtonPressedEventArgs e) => null;
}
