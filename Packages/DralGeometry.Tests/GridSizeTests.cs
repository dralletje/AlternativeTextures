using DralGeometry;

namespace DralGeometry.Tests;

public class GridSizeTests
{
    public static TheoryData<int, int> Sizes => new() { { 1, 1 }, { 3, 5 }, { 4, 6 }, { 4, 1 }, { 1, 3 }, { 2, 3 } };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void CoordsOrderMatchesPositionForIndex(int rows, int columns)
    {
        var size = new GridSize(rows: rows, columns: columns);
        var coords = size.Coords();

        Assert.Equal(size.Count, coords.Count);
        for (var index = 0; index < size.Count; index++)
        {
            Assert.Equal(size.PositionForIndex(index), coords[index]);
        }
    }

    [Fact]
    public void CoordsAreRowMajor()
    {
        var size = new GridSize(rows: 2, columns: 3);
        Assert.Equal([(0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1)], size.Coords());
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void ColumnForAndRowForMatchPositionForIndex(int rows, int columns)
    {
        var size = new GridSize(rows: rows, columns: columns);
        for (var index = 0; index < size.Count; index++)
        {
            Assert.Equal((size.ColumnFor(index), size.RowFor(index)), size.PositionForIndex(index));
        }
    }

    [Fact]
    public void ColumnForAndRowFor()
    {
        var size = new GridSize(rows: 3, columns: 5);
        Assert.Equal(0, size.ColumnFor(0));
        Assert.Equal(0, size.RowFor(0));
        Assert.Equal(4, size.ColumnFor(4));
        Assert.Equal(0, size.RowFor(4));
        Assert.Equal(0, size.ColumnFor(5));
        Assert.Equal(1, size.RowFor(5));
        Assert.Equal(2, size.ColumnFor(12));
        Assert.Equal(2, size.RowFor(12));
        Assert.Equal((4, 2), size.PositionForIndex(14));
    }

    [Theory]
    [InlineData(3, 5, 15)]
    [InlineData(1, 1, 1)]
    [InlineData(0, 4, 0)]
    [InlineData(4, 0, 0)]
    public void Count(int rows, int columns, int expected)
    {
        Assert.Equal(expected, new GridSize(rows: rows, columns: columns).Count);
    }

    [Fact]
    public void NegativeIndexThrows()
    {
        var size = new GridSize(rows: 3, columns: 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => size.ColumnFor(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => size.RowFor(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => size.PositionForIndex(-1));
    }

    [Fact]
    public void TooHighIndexThrows()
    {
        var size = new GridSize(rows: 3, columns: 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => size.ColumnFor(15));
        Assert.Throws<ArgumentOutOfRangeException>(() => size.RowFor(15));
        Assert.Throws<ArgumentOutOfRangeException>(() => size.PositionForIndex(15));
    }

    [Fact]
    public void ZeroColumnsThrowsInsteadOfDividingByZero()
    {
        var size = new GridSize(rows: 3, columns: 0);
        Assert.Throws<InvalidOperationException>(() => size.ColumnFor(0));
        Assert.Throws<InvalidOperationException>(() => size.RowFor(0));
        Assert.Throws<InvalidOperationException>(() => size.PositionForIndex(0));
        Assert.Empty(size.Coords());
    }

    [Fact]
    public void NegativeSizeThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridSize(rows: -1, columns: 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridSize(rows: 3, columns: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridSize(rows: 3, columns: 3) with { Columns = -1 });
    }

    [Fact]
    public void ValueEqualityAfterWith()
    {
        var size = new GridSize(rows: 3, columns: 5);
        var changed = size with { Rows = 4 };

        Assert.Equal(new GridSize(rows: 4, columns: 5), changed);
        Assert.Equal(new GridSize(rows: 4, columns: 5).GetHashCode(), changed.GetHashCode());
        Assert.NotEqual(size, changed);
        Assert.Equal(size, changed with { Rows = 3 });
        Assert.Equal(3, size.Rows);
    }

    [Fact]
    public void HasOnlyRowsAndColumnsProperties()
    {
        /// Regression: `record GridSize(int rows, int columns)` also generated `rows`/`columns` properties
        var properties = typeof(GridSize).GetProperties().Select(p => p.Name).Order().ToArray();
        Assert.Equal(["Columns", "Count", "Rows"], properties);
    }
}
