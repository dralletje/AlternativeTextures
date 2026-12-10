using Dral.Signals;

namespace Dral.Signals.Tests;

public class StateTests
{
    [Fact]
    public void ReadingOutsideAWatcherDoesNotSubscribe()
    {
        var state = new State<int>(1);
        _ = state.Value;
        Assert.Equal(0, state.SubscriberCount);
    }

    [Fact]
    public void SettingTheSameValueDoesNotNotify()
    {
        var state = new State<string>("a");
        var changes = 0;
        using var watcher = new Watcher<string>(() => state.Value, onChange: () => changes++);

        state.Value = "a";
        Assert.Equal(0, changes);
        Assert.False(watcher.HasChanges);

        state.Value = "b";
        Assert.Equal(1, changes);
        Assert.True(watcher.HasChanges);
    }

    [Fact]
    public void RecordsCompareByValue()
    {
        var state = new State<(int, int)?>((1, 2));
        var changes = 0;
        using var watcher = new Watcher<(int, int)?>(() => state.Value, onChange: () => changes++);

        state.Value = (1, 2);
        Assert.Equal(0, changes);
    }
}

public class WatcherTests
{
    [Fact]
    public void RunsImmediatelyAndKeepsItsValue()
    {
        var state = new State<int>(3);
        using var watcher = new Watcher<int>(() => state.Value * 2);
        Assert.Equal(6, watcher.Value);
        Assert.False(watcher.HasChanges);
    }

    [Fact]
    public void DoesNotRerunByItself()
    {
        var state = new State<int>(1);
        var runs = 0;
        using var watcher = new Watcher<int>(() =>
        {
            runs++;
            return state.Value;
        });

        state.Value = 2;
        state.Value = 3;
        Assert.Equal(1, runs);
        Assert.Equal(1, watcher.Value);
        Assert.True(watcher.HasChanges);

        Assert.Equal(3, watcher.Run());
        Assert.False(watcher.HasChanges);
    }

    [Fact]
    public void RerunningDoesNotPileUpSubscriptions()
    {
        var state = new State<int>(1);
        using var watcher = new Watcher<int>(() => state.Value + state.Value);
        for (var i = 0; i < 5; i++)
        {
            state.Value = i + 10;
            watcher.Run();
        }
        Assert.Equal(1, state.SubscriberCount);
    }

    [Fact]
    public void OnlyTracksWhatTheLastRunRead()
    {
        var useA = new State<bool>(true);
        var a = new State<int>(1);
        var b = new State<int>(2);
        using var watcher = new Watcher<int>(() => useA.Value ? a.Value : b.Value);
        Assert.Equal(1, a.SubscriberCount);
        Assert.Equal(0, b.SubscriberCount);

        useA.Value = false;
        watcher.Run();
        Assert.Equal(0, a.SubscriberCount);
        Assert.Equal(1, b.SubscriberCount);

        a.Value = 100;
        Assert.False(watcher.HasChanges);
        b.Value = 200;
        Assert.True(watcher.HasChanges);
    }

    [Fact]
    public void DisposeUnsubscribesAndPreventsRunning()
    {
        var state = new State<int>(1);
        var changes = 0;
        var watcher = new Watcher<int>(() => state.Value, onChange: () => changes++);

        watcher.Dispose();
        Assert.Equal(0, state.SubscriberCount);
        Assert.True(watcher.IsDisposed);

        state.Value = 2;
        Assert.Equal(0, changes);
        Assert.Throws<ObjectDisposedException>(() => watcher.Run());
    }

    [Fact]
    public void CanBeDisposedFromItsOwnOnChange()
    {
        /// This is what LayoutMenu does when it notices it was closed
        var state = new State<int>(1);
        Watcher<int>? watcher = null;
        watcher = new Watcher<int>(() => state.Value, onChange: () => watcher!.Dispose());

        state.Value = 2;
        Assert.True(watcher.IsDisposed);
        Assert.Equal(0, state.SubscriberCount);
    }

    [Fact]
    public void CanRerunFromItsOwnOnChange()
    {
        var state = new State<int>(1);
        Watcher<int>? watcher = null;
        watcher = new Watcher<int>(() => state.Value, onChange: () => watcher!.Run());

        state.Value = 2;
        Assert.Equal(2, watcher.Value);
        state.Value = 3;
        Assert.Equal(3, watcher.Value);
        Assert.Equal(1, state.SubscriberCount);
    }

    [Fact]
    public void AThrowingRunRestoresTheContext()
    {
        var state = new State<int>(1);
        var other = new State<int>(1);
        var shouldThrow = false;
        using var watcher = new Watcher<int>(() =>
        {
            var value = state.Value;
            if (shouldThrow)
                throw new InvalidOperationException("boom");
            return value;
        });

        shouldThrow = true;
        Assert.Throws<InvalidOperationException>(() => watcher.Run());

        /// Reads after the failed run must not be attributed to the watcher
        _ = other.Value;
        Assert.Equal(0, other.SubscriberCount);
        Assert.Null(ReactiveContext.Current);

        /// And the watcher still works afterwards
        shouldThrow = false;
        state.Value = 5;
        Assert.Equal(5, watcher.Run());
    }

    [Fact]
    public void NestedWatchersTrackSeparately()
    {
        var outer = new State<int>(1);
        var inner = new State<int>(1);
        Watcher<int>? innerWatcher = null;
        using var outerWatcher = new Watcher<int>(() =>
        {
            innerWatcher ??= new Watcher<int>(() => inner.Value);
            return outer.Value;
        });

        inner.Value = 2;
        Assert.True(innerWatcher!.HasChanges);
        Assert.False(outerWatcher.HasChanges);

        /// The outer read after the inner watcher was created still belongs to the outer watcher
        outer.Value = 2;
        Assert.True(outerWatcher.HasChanges);
        innerWatcher.Dispose();
    }

    [Fact]
    public void UntypedWatcherReruns()
    {
        var state = new State<int>(1);
        var seen = new List<int>();
        using var watcher = new Watcher(() => seen.Add(state.Value));
        state.Value = 2;
        Assert.True(watcher.HasChanges);
        watcher.Run();
        Assert.Equal([1, 2], seen);
    }
}

public class ComputedTests
{
    [Fact]
    public void IsLazyAndCached()
    {
        var state = new State<int>(2);
        var computes = 0;
        var computed = new Computed<int>(() =>
        {
            computes++;
            return state.Value * 10;
        });
        Assert.Equal(0, computes);

        Assert.Equal(20, computed.Value);
        Assert.Equal(20, computed.Value);
        Assert.Equal(1, computes);

        state.Value = 3;
        Assert.Equal(1, computes);
        Assert.Equal(30, computed.Value);
        Assert.Equal(2, computes);
    }

    [Fact]
    public void NotifiesWatchersThroughIt()
    {
        var state = new State<int>(1);
        var computed = new Computed<int>(() => state.Value + 1);
        using var watcher = new Watcher<int>(() => computed.Value);
        Assert.Equal(2, watcher.Value);

        state.Value = 5;
        Assert.True(watcher.HasChanges);
        Assert.Equal(6, watcher.Run());
    }

    [Fact]
    public void SharedDependencyGivesConsistentValuesWhenPulled()
    {
        /// a → b, a → c, watcher reads b and c: after a change, a re-run sees both updated
        var a = new State<int>(1);
        var b = new Computed<int>(() => a.Value * 2);
        var c = new Computed<int>(() => a.Value * 3);
        using var watcher = new Watcher<(int, int)>(() => (b.Value, c.Value));

        a.Value = 10;
        Assert.True(watcher.HasChanges);
        Assert.Equal((20, 30), watcher.Run());
    }

    [Fact]
    public void ChainsOfComputedsUpdate()
    {
        var state = new State<int>(1);
        var plusOne = new Computed<int>(() => state.Value + 1);
        var doubled = new Computed<int>(() => plusOne.Value * 2);
        using var watcher = new Watcher<int>(() => doubled.Value);
        Assert.Equal(4, watcher.Value);

        state.Value = 4;
        Assert.True(watcher.HasChanges);
        Assert.Equal(10, watcher.Run());
    }

    [Fact]
    public void ReadingItInsideAWatcherDoesNotLeakItsDependenciesToTheWatcher()
    {
        var state = new State<int>(1);
        var computed = new Computed<int>(() => state.Value);
        using var watcher = new Watcher<int>(() => computed.Value);

        /// Only the computed subscribes to the state; the watcher subscribes to the computed
        Assert.Equal(1, state.SubscriberCount);
    }

    [Fact]
    public void DisposeUnsubscribesButStillWorksWhenReadAgain()
    {
        var state = new State<int>(1);
        var computed = new Computed<int>(() => state.Value);
        Assert.Equal(1, computed.Value);
        Assert.Equal(1, state.SubscriberCount);

        computed.Dispose();
        Assert.Equal(0, state.SubscriberCount);

        state.Value = 2;
        Assert.Equal(2, computed.Value);
    }

    [Fact]
    public void AThrowingComputeIsRetried()
    {
        var state = new State<int>(0);
        var computed = new Computed<int>(() => 10 / state.Value);
        Assert.Throws<DivideByZeroException>(() => computed.Value);
        Assert.Null(ReactiveContext.Current);

        state.Value = 2;
        Assert.Equal(5, computed.Value);
    }
}

public class DerivedStateTests
{
    [Fact]
    public void MappedStateReadsAndWritesThrough()
    {
        var celsius = new State<double>(100);
        var fahrenheit = new MappedState<double, double>(celsius, c => (c * 9 / 5) + 32, f => (f - 32) * 5 / 9);
        Assert.Equal(212, fahrenheit.Value);

        fahrenheit.Value = 32;
        Assert.Equal(0, celsius.Value);
    }

    [Fact]
    public void ClampedStateClampsBothWays()
    {
        var raw = new State<int>(50);
        var clamped = new ClampedState(raw, Min: 0, Max: 10);
        Assert.Equal(10, clamped.Value);

        clamped.Value = -5;
        Assert.Equal(0, raw.Value);
    }

    [Fact]
    public void WatchersTrackThroughDerivedStates()
    {
        var raw = new State<int>(1);
        var clamped = new ClampedState(raw, Min: 0, Max: 10);
        using var watcher = new Watcher<int>(() => clamped.Value);

        raw.Value = 2;
        Assert.True(watcher.HasChanges);
    }
}
