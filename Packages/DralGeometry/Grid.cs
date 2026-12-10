using System.Collections.Generic;
using System.Drawing;

namespace DralGeometry;

/// Size of a grid, with indexes running row-major (left to right, then top to bottom).
///
/// Not a positional record on purpose: the constructor parameters stay lowercase (`new(rows: 3, columns: 5)`)
/// while the properties are `Rows`/`Columns`, without generating duplicate `rows`/`columns` properties.
public record GridSize
{
    public GridSize(int rows, int columns)
    {
        Rows = rows;
        Columns = columns;
    }

    public int Rows
    {
        get;
        init => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(Rows), value, "Negative rows");
    }

    public int Columns
    {
        get;
        init =>
            field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(Columns), value, "Negative columns");
    }

    public int Count => Rows * Columns;

    /// All coordinates in the grid, in index order (row-major), so `Coords()[i] == PositionForIndex(i)`.
    public List<(int Column, int Row)> Coords() =>
        [
            .. from row in Enumerable.Range(0, Rows)
            from column in Enumerable.Range(0, Columns)
            select (column, row),
        ];

    public int ColumnFor(int index)
    {
        GuardIndex(index);
        return index % Columns;
    }

    public int RowFor(int index)
    {
        GuardIndex(index);
        return index / Columns;
    }

    public (int Column, int Row) PositionForIndex(int index)
    {
        GuardIndex(index);
        return (index % Columns, index / Columns);
    }

    void GuardIndex(int index)
    {
        if (Columns == 0)
            throw new InvalidOperationException("GridSize has no columns");
        if (index < 0)
            throw new ArgumentOutOfRangeException(nameof(index), index, "Negative index");
        if (index >= Count)
            throw new ArgumentOutOfRangeException(nameof(index), index, "Higher index than possible in the GridSize");
    }
}

public static class GridExtensions
{
    extension(Rectangle rectangle)
    {
        public IEnumerable<Rectangle> SliceToGrid(GridSize gridSize)
        {
            if (gridSize.Columns == 0 || gridSize.Rows == 0)
                return [];

            var sliceWidth = rectangle.Width / gridSize.Columns;
            var sliceHeight = rectangle.Height / gridSize.Rows;
            return Enumerable
                .Range(0, gridSize.Rows)
                .SelectMany(row =>
                    Enumerable
                        .Range(0, gridSize.Columns)
                        .Select(column => new Rectangle(
                            rectangle.X + (sliceWidth * column),
                            rectangle.Y + (sliceHeight * row),
                            sliceWidth,
                            sliceHeight
                        ))
                );
        }
    }
}
