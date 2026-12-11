using Dral.Extensions;

namespace Dral.Extensions.Tests;

public class DictionaryTests
{
    [Fact]
    public void GetValueOrNull_gives_the_value_or_null()
    {
        IDictionary<string, string> dictionary = new Dictionary<string, string> { ["a"] = "apple" };
        Assert.Equal("apple", dictionary.GetValueOrNull("a"));
        Assert.Null(dictionary.GetValueOrNull("b"));
    }

    [Fact]
    public void GetValueOrNullable_tells_missing_apart_from_default()
    {
        IDictionary<string, int> dictionary = new Dictionary<string, int> { ["zero"] = 0 };
        Assert.Equal(0, dictionary.GetValueOrNullable("zero"));
        Assert.Null(dictionary.GetValueOrNullable("one"));
    }
}

public class EnumerableTests
{
    [Fact]
    public void WhereNotNull_drops_null_references()
    {
        string?[] items = ["a", null, "b"];
        Assert.Equal(["a", "b"], items.WhereNotNull());
    }

    [Fact]
    public void WhereNotNull_unwraps_nullable_values()
    {
        int?[] items = [1, null, 0];
        Assert.Equal([1, 0], items.WhereNotNull());
    }
}

public class EnumTests
{
    enum Fruit
    {
        Apple,
        Pear,
    }

    [Fact]
    public void ParseOrNull_parses_names()
    {
        Assert.Equal(Fruit.Pear, Enum.ParseOrNull<Fruit>("Pear"));
        Assert.Equal(Fruit.Pear, Enum.ParseOrNull<Fruit>("pear", ignoreCase: true));
    }

    [Fact]
    public void ParseOrNull_gives_null_for_unknown_names()
    {
        Assert.Null(Enum.ParseOrNull<Fruit>("Banana"));
        Assert.Null(Enum.ParseOrNull<Fruit>("pear"));
    }
}

public class ActionDisposableTests
{
    [Fact]
    public void Runs_the_action_on_dispose()
    {
        var disposed = 0;
        var disposable = new ActionDisposable(() => disposed++);
        Assert.Equal(0, disposed);
        disposable.Dispose();
        Assert.Equal(1, disposed);
    }
}

public class FunctionTests
{
    [Fact]
    public void Run_and_Tap_give_the_result()
    {
        Assert.Equal(3, Function.Run(() => 1 + 2));
        Assert.Equal("x", Function.Tap(() => "x"));
    }
}
