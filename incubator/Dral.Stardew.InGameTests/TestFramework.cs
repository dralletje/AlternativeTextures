using System;
using System.Collections.Generic;
using StardewModdingAPI;

namespace Dral.Stardew.InGameTests;

/// <summary>
/// One in-game test. The body is a coroutine: it runs on the game thread (inside UpdateTicked)
/// and can <c>yield return</c> a <see cref="Wait"/> to let the game run before continuing.
/// </summary>
public record InGameTest(string Name, Func<TestContext, IEnumerable<Wait>> Body);

/// Things a test can wait for between steps.
public abstract record Wait
{
    /// Let the game run for <paramref name="Count"/> update ticks.
    public static Wait Ticks(int Count = 1) => new TicksWait(Count);

    /// Wait for the world to be drawn <paramref name="Count"/> times (so draw patches ran).
    public static Wait Draws(int Count = 1) => new DrawsWait(Count);

    /// Wait (at most <paramref name="TimeoutTicks"/>) until <paramref name="Condition"/> holds.
    public static Wait Until(Func<bool> Condition, string What, int TimeoutTicks = 600) =>
        new UntilWait(Condition, What, TimeoutTicks);

    /// Run <paramref name="Action"/> while the game is mid-draw (inside SMAPI's RenderedWorld,
    /// with the game's SpriteBatch begun), like a Harmony draw prefix would.
    public static Wait DuringDraw(Action Action) => new DuringDrawWait(Action);
}

public sealed record TicksWait(int Count) : Wait;

public sealed record DrawsWait(int Count) : Wait;

public sealed record UntilWait(Func<bool> Condition, string What, int TimeoutTicks) : Wait;

public sealed record DuringDrawWait(Action Action) : Wait;

/// Thrown by asserts. Excluded from the "unexpected exception" bookkeeping.
public sealed class TestFailedException(string message) : Exception(message);

/// Thrown to skip a test whose preconditions don't hold in the loaded save (e.g. no stable).
public sealed class TestSkippedException(string message) : Exception(message);

public sealed class TestContext(IModHelper helper, IMonitor monitor)
{
    public IModHelper Helper { get; } = helper;
    public IMonitor Monitor { get; } = monitor;

    readonly List<Action> cleanups = [];
    public readonly List<string> Notes = [];

    /// Register an undo step. Cleanups run after the test (also when it fails), last-registered first.
    public void Defer(Action cleanup) => cleanups.Add(cleanup);

    /// Extra information that ends up in the results file, e.g. how many textures were checked.
    public void Note(string note) => Notes.Add(note);

    public IEnumerable<Exception> RunCleanups()
    {
        for (var i = cleanups.Count - 1; i >= 0; i--)
        {
            Exception? error = null;
            try
            {
                cleanups[i]();
            }
            catch (Exception e)
            {
                error = e;
            }
            if (error is not null)
                yield return error;
        }
        cleanups.Clear();
    }

    ///////////////////////////////////////////////////////////////

    public void True(bool condition, string message)
    {
        if (!condition)
            throw new TestFailedException(message);
    }

    public void False(bool condition, string message) => True(!condition, message);

    public void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new TestFailedException($"{what}: expected {Show(expected)}, got {Show(actual)}");
    }

    public void NotEqual<T>(T unexpected, T actual, string what)
    {
        if (EqualityComparer<T>.Default.Equals(unexpected, actual))
            throw new TestFailedException($"{what}: did not expect {Show(actual)}");
    }

    public T NotNull<T>(T? value, string what)
        where T : class
    {
        return value ?? throw new TestFailedException($"{what}: was null");
    }

    public T NotNull<T>(T? value, string what)
        where T : struct
    {
        return value ?? throw new TestFailedException($"{what}: was null");
    }

    public void Null<T>(T? value, string what)
    {
        if (value is not null)
            throw new TestFailedException($"{what}: expected null, got {Show(value)}");
    }

    public void NoThrow(Action action, string what)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            throw new TestFailedException($"{what}: threw {e.GetType().Name}: {e.Message}");
        }
    }

    public Exception Skip(string reason) => new TestSkippedException(reason);

    static string Show<T>(T value) => value is null ? "null" : $"'{value}'";
}
