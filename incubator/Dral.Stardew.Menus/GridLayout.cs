using System;
using System.Collections.Generic;
using Dral.Sprites;
using DralGeometry;

namespace Dral.Stardew.Menus;

/// A grid as a loop, where the body draws one cell: `foreach (var (coord, item) in GridLayout.Create(UI, size, items)) { UI += ...; }`.
/// It has a copy of the DrawableBuilder, because net6.0 has no ref fields. That works for as long as its state is in classes.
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
