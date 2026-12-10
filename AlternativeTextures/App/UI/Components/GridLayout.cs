using System;
using System.Collections.Generic;
using DralGeometry;
using Dral.Sprites;
using Incubator.MonoGame;

namespace AlternativeTextures.App.UI;

/// Lays out `Items` in a grid, opening a `UI.Group` for the cell of every item while the `foreach` body runs:
/// <code>
/// foreach (var (coord, item) in GridLayout.Create(UI, size, items)) { UI += ...; }
/// </code>
///
/// NOTE: This takes the `DrawableBuilder` by value, not by `ref`. The `foreach` enumerator would have to store
/// a `ref DrawableBuilder` field, and that isn't possible: a ref field can't refer to a ref struct (CS9050),
/// and net6.0 (what SMAPI runs on) doesn't support ref fields at all (CS9064). Copying works because all the state of a
/// `DrawableBuilder` that changes while rendering (the layer stack and the handler collectors)
/// lives in reference types, so the copy and the original share it.
/// If `DrawableBuilder` ever gets mutable value-type state, this has to change.
public static class GridLayout
{
    public static Implementation<T> Create<T>(DrawableBuilder UI, GridSize Size, IEnumerable<T> Items) =>
        new(UI, Size, Items);

    public ref struct Implementation<Element>(DrawableBuilder UI, GridSize Size, IEnumerable<Element> Items)
    {
        private DrawableBuilder _ui = UI;

        public Enumerator GetEnumerator() => new Enumerator(_ui, Items, Size);

        public ref struct Enumerator(DrawableBuilder UI, IEnumerable<Element> items, GridSize size)
        {
            private DrawableBuilder _UI = UI;

            private int index = -1;
            private readonly IEnumerator<Element> enumerator = items.GetEnumerator();
            private ActionDisposableStruct _currentGroup = new();

            public ((int column, int row), Element) Current =>
                ((size.ColumnFor(index), size.RowFor(index)), enumerator.Current);

            public bool MoveNext()
            {
                if (enumerator.MoveNext() is false)
                    return false;

                index++;
                // Close the group from the previous iteration (before reading `_UI.Frame`!)
                _currentGroup.Dispose();
                _currentGroup = new();

                var itemWidth = _UI.Frame.Width / size.Columns;
                var itemHeight = _UI.Frame.Height / size.Rows;
                var x = _UI.Frame.X + (itemWidth * size.ColumnFor(index));
                var y = _UI.Frame.Y + (itemHeight * size.RowFor(index));

                // Open the scope for the current iteration
                _currentGroup = _UI.Group(new(x: x, y: y, width: itemWidth, height: itemHeight));

                return true;
            }

            // Duck-typed Dispose called automatically by 'foreach'
            public void Dispose()
            {
                _currentGroup.Dispose();
                _currentGroup = new();
                enumerator.Dispose();
            }
        }
    }
}
