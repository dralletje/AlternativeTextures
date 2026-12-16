#if INGAME_TESTS
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AlternativeTextures.InGameTests;

/// <summary>
/// Drives the in-game tests. Only compiled into the <c>InGameTests</c> build configuration
/// (see <c>just test-ingame</c>), and only does anything when <c>AT_TEST_SAVE</c> is set.
///
/// Flow: title screen → load the save named in <c>AT_TEST_SAVE</c> → wait until the player is free
/// → run every test (optionally filtered by <c>AT_TEST_FILTER</c>: parts of names, separated by |) → write JSON results to
/// <c>AT_TEST_RESULTS</c> → exit the game with code 0 (all passed) / 1 (failures) / 2 (harness problem).
///
/// Both our mods have tests, of which one runs after the other, in the same game: `next` is the mod whose turn it is
/// after this one, if it's there, and `after` the one to wait for. The last one exits the game.
///
/// The game is never saved, so the save file on disk is not modified.
/// </summary>
sealed class TestRunner(IModHelper helper, IMonitor monitor, IEnumerable<InGameTest> allTests, string? after = null, string? next = null)
{
    const string SaveEnv = "AT_TEST_SAVE";
    const string ResultsEnv = "AT_TEST_RESULTS";
    const string FilterEnv = "AT_TEST_FILTER";
    /// Set by a runner that's done: the id of the mod whose turn it is now
    const string TurnEnv = "AT_TEST_TURN";

    const int TestTimeoutTicks = 60 * 60; // a minute per test
    static readonly TimeSpan GlobalTimeout = TimeSpan.FromMinutes(15);

    enum Phase
    {
        WaitingForTurn,
        WaitingForTitle,
        Loading,
        Settling,
        Running,
        Done,
    }

    record TestResult(string Name, string Status, string? Message, double Seconds, List<string> Notes, List<string> ModExceptions);

    record Report(string Summary, int ExitCode, string Save, int Passed, int Failed, int Skipped, double Seconds, List<TestResult> Tests);

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    Phase phase = after is null ? Phase.WaitingForTitle : Phase.WaitingForTurn;
    string saveName = "";
    string resultsPath = "";
    int phaseTicks = 0;
    readonly Stopwatch globalClock = new();

    List<InGameTest> tests = [];
    int testIndex = -1;
    readonly List<TestResult> results = [];

    /// State of the running test
    TestContext? context;
    IEnumerator<Wait>? steps;
    Wait? currentWait;
    int waitTicks = 0;
    int pendingDraws = 0;
    Action? pendingDrawAction;
    Exception? drawActionError;
    int testTicks = 0;
    readonly Stopwatch testClock = new();

    /// Exceptions thrown with mod code on the stack, collected while tests run
    static volatile bool capturing = false;
    [ThreadStatic]
    static bool inFirstChanceHandler;
    static readonly ConcurrentQueue<string> modExceptions = new();

    public void Start()
    {
        saveName = Environment.GetEnvironmentVariable(SaveEnv) ?? "";
        if (saveName.Length == 0)
        {
            monitor.Log(
                $"In-game tests are compiled in, but {SaveEnv} is not set, so they won't run. Use `just test-ingame`.",
                LogLevel.Info
            );
            return;
        }
        if (TwoPlayers.IsGuest)
        {
            StartCapturing();
            return;
        }

        resultsPath =
            Environment.GetEnvironmentVariable(ResultsEnv)
            ?? Path.Combine(Constants.DataPath, "ErrorLogs", "AlternativeTextures-ingame-tests.json");

        var filter = Environment.GetEnvironmentVariable(FilterEnv);
        tests = [.. allTests.Where(t => string.IsNullOrEmpty(filter) || filter.Split('|').Any(part => t.Name.Contains(part, StringComparison.OrdinalIgnoreCase)))];

        monitor.Log($"In-game tests: {tests.Count} test(s), save '{saveName}', results → {resultsPath}", LogLevel.Alert);

        AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        globalClock.Start();
    }

    ///////////////////////////////////////////////////////////////

    void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        phaseTicks++;
        if (globalClock.Elapsed > GlobalTimeout && phase is not Phase.Done)
        {
            Finish($"Global timeout of {GlobalTimeout} reached in phase {phase}", exitCode: 2);
            return;
        }

        try
        {
            switch (phase)
            {
                case Phase.WaitingForTurn:
                    if (Environment.GetEnvironmentVariable(TurnEnv) == helper.ModRegistry.ModID)
                    {
                        results.AddRange(JsonSerializer.Deserialize<Report>(File.ReadAllText(resultsPath), Json)!.Tests);
                        GoTo(Phase.Settling);
                    }
                    break;
                case Phase.WaitingForTitle:
                    TickWaitingForTitle();
                    break;
                case Phase.Loading:
                    if (Context.IsWorldReady)
                        GoTo(Phase.Settling);
                    else if (phaseTicks > 60 * 120)
                        Finish($"Save '{saveName}' didn't finish loading within two minutes", exitCode: 2);
                    break;
                case Phase.Settling:
                    TickSettling();
                    break;
                case Phase.Running:
                    TickRunning();
                    break;
            }
        }
        catch (Exception error)
        {
            Finish($"Test harness crashed: {error}", exitCode: 2);
        }
    }

    void GoTo(Phase next)
    {
        monitor.Log($"In-game tests: {phase} → {next}", LogLevel.Debug);
        phase = next;
        phaseTicks = 0;
    }

    void TickWaitingForTitle()
    {
        /// Give the title menu a moment, so it's done setting itself up
        if (Game1.activeClickableMenu is not TitleMenu || TitleMenu.subMenu is not null || phaseTicks < 30)
            return;

        var savePath = Path.Combine(Constants.SavesPath, saveName);
        if (!Directory.Exists(savePath))
        {
            Finish($"Save folder '{savePath}' doesn't exist", exitCode: 2);
            return;
        }

        /// Same as CoopMenu.HostFileSlot.Activate
        if (TwoPlayers.Enabled)
            Game1.multiplayerMode = 2;
        /// Same as LoadGameMenu.SaveFileSlot.Activate
        SaveGame.Load(saveName);
        Game1.exitActiveMenu();
        GoTo(Phase.Loading);
    }

    void TickSettling()
    {
        /// Let the day start (mail, morning dialogue, ...) and the world draw a bit
        if (phaseTicks < 120)
            return;

        if (!Context.IsPlayerFree)
        {
            if (phaseTicks < 60 * 20)
                return;

            /// Something (an event, a dialogue) is still up. Dismiss menus, and give up on events.
            if (Game1.activeClickableMenu is not null)
            {
                Game1.exitActiveMenu();
                return;
            }
            if (Game1.eventUp)
            {
                Finish("An event is playing after loading the save; pick a save where the morning is quiet", exitCode: 2);
                return;
            }
        }

        capturing = true;
        modExceptions.Clear();
        GoTo(Phase.Running);
        StartNextTest();
    }

    ///////////////////////////////////////////////////////////////

    void StartNextTest()
    {
        testIndex++;
        if (testIndex >= tests.Count)
        {
            var failed = results.Count(r => r.Status is "failed" or "error");
            Finish(failed == 0 ? "All tests passed" : $"{failed} test(s) failed", exitCode: failed == 0 ? 0 : 1);
            return;
        }

        var test = tests[testIndex];
        monitor.Log($"▶ {test.Name}", LogLevel.Info);
        context = new TestContext(helper, monitor);
        modExceptions.Clear();
        currentWait = null;
        pendingDraws = 0;
        pendingDrawAction = null;
        drawActionError = null;
        testTicks = 0;
        testClock.Restart();

        try
        {
            steps = test.Body(context).GetEnumerator();
        }
        catch (Exception error)
        {
            EndTest(error);
        }
    }

    void TickRunning()
    {
        if (steps is null || context is null)
            return;

        testTicks++;
        if (testTicks > TestTimeoutTicks)
        {
            EndTest(new TestFailedException($"Timed out after {TestTimeoutTicks} ticks (waiting for {currentWait})"));
            return;
        }

        try
        {
            /// In here, so a timeout only fails its own test
            if (!IsWaitOver())
                return;

            if (steps.MoveNext())
            {
                currentWait = steps.Current;
                waitTicks = 0;
                switch (currentWait)
                {
                    case DrawsWait draws:
                        pendingDraws = draws.Count;
                        break;
                    case DuringDrawWait duringDraw:
                        pendingDrawAction = duringDraw.Action;
                        drawActionError = null;
                        break;
                }
            }
            else
            {
                EndTest(null);
            }
        }
        catch (Exception error)
        {
            EndTest(error);
        }
    }

    bool IsWaitOver()
    {
        waitTicks++;
        switch (currentWait)
        {
            case null:
                return true;
            case TicksWait ticks:
                return waitTicks > ticks.Count;
            case DrawsWait:
                return pendingDraws <= 0;
            case DuringDrawWait:
                if (pendingDrawAction is not null)
                    return false;
                if (drawActionError is { } error)
                {
                    drawActionError = null;
                    throw error;
                }
                return true;
            case UntilWait until:
                if (until.Condition())
                    return true;
                if (waitTicks > until.TimeoutTicks)
                    throw new TestFailedException($"Timed out after {until.TimeoutTicks} ticks waiting for: {until.What}");
                return false;
            default:
                throw new InvalidOperationException($"Unknown wait {currentWait}");
        }
    }

    void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (phase is not Phase.Running)
            return;

        if (pendingDraws > 0)
            pendingDraws--;

        if (pendingDrawAction is { } action)
        {
            pendingDrawAction = null;
            try
            {
                action();
            }
            catch (Exception error)
            {
                drawActionError = error;
            }
        }
    }

    void EndTest(Exception? error)
    {
        var test = tests[testIndex];
        var notes = context?.Notes ?? [];

        var cleanupErrors = context?.RunCleanups().ToList() ?? [];
        steps?.Dispose();
        steps = null;

        var exceptions = modExceptions.Distinct().Take(10).ToList();
        modExceptions.Clear();

        var (status, message) = error switch
        {
            null when exceptions.Count > 0 => ("failed", $"{exceptions.Count} unexpected exception(s) in mod code"),
            null when cleanupErrors.Count > 0 => ("failed", $"Cleanup failed: {cleanupErrors[0].Message}"),
            null => ("passed", (string?)null),
            TestSkippedException skip => ("skipped", skip.Message),
            TestFailedException failure => ("failed", failure.Message),
            _ => ("error", $"{error.GetType().Name}: {error.Message}\n{error.StackTrace}"),
        };

        results.Add(new(test.Name, status, message, testClock.Elapsed.TotalSeconds, notes, exceptions));

        var level = status switch
        {
            "passed" => LogLevel.Info,
            "skipped" => LogLevel.Warn,
            _ => LogLevel.Error,
        };
        monitor.Log($"{status.ToUpperInvariant()} {test.Name}{(message is null ? "" : $": {message}")}", level);
        foreach (var exception in exceptions)
            monitor.Log($"    {exception}", level);

        context = null;
        StartNextTest();
    }

    ///////////////////////////////////////////////////////////////

    /// For the guest, which runs no tests itself
    void StartCapturing()
    {
        capturing = true;
        AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
    }

    /// Exceptions in mod code since the last time
    public static List<string> TakeModExceptions()
    {
        var exceptions = modExceptions.Distinct().Take(10).ToList();
        modExceptions.Clear();
        return exceptions;
    }

    static readonly string[] ModNamespaces = ["AlternativeTextures", "AlternativeTexturesPaintTools", "Dral", "DralGeometry"];

    static void OnFirstChanceException(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
    {
        if (!capturing || inFirstChanceHandler)
            return;
        if (e.Exception is TestFailedException or TestSkippedException)
            return;

        inFirstChanceHandler = true;
        try
        {
            /// The handler runs on the throwing thread, so the current stack is the thrower's stack
            var frames = new StackTrace(1, false).GetFrames();
            var modFrame = frames
                .Select(frame => frame.GetMethod())
                .FirstOrDefault(method =>
                    method?.DeclaringType?.Namespace is { } ns
                    && ModNamespaces.Any(prefix => ns == prefix || ns.StartsWith(prefix + "."))
                    && !ns.Contains(".InGameTests")
                );

            if (modFrame is not null)
            {
                modExceptions.Enqueue(
                    $"{e.Exception.GetType().Name}: {e.Exception.Message} (in {modFrame.DeclaringType?.Name}.{modFrame.Name})"
                );
            }
        }
        catch
        {
            /// Never let bookkeeping throw from inside another throw
        }
        finally
        {
            inFirstChanceHandler = false;
        }
    }

    ///////////////////////////////////////////////////////////////

    void Finish(string summary, int exitCode)
    {
        if (phase is Phase.Done)
            return;
        phase = Phase.Done;
        capturing = false;

        /// Tests that never ran (harness problem) still show up in the results
        for (var i = Math.Max(testIndex + (context is null ? 1 : 0), 0); i < tests.Count; i++)
        {
            if (results.All(r => r.Name != tests[i].Name))
                results.Add(new(tests[i].Name, "not-run", summary, 0, [], []));
        }

        var report = new Report(
            summary,
            exitCode,
            saveName,
            Passed: results.Count(r => r.Status == "passed"),
            Failed: results.Count(r => r.Status is "failed" or "error"),
            Skipped: results.Count(r => r.Status == "skipped"),
            globalClock.Elapsed.TotalSeconds,
            results
        );

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(resultsPath)!);
            File.WriteAllText(resultsPath, JsonSerializer.Serialize(report, Json));
        }
        catch (Exception error)
        {
            monitor.Log($"Couldn't write test results to {resultsPath}: {error}", LogLevel.Error);
            exitCode = 2;
        }

        if (exitCode is not 2 && next is not null && helper.ModRegistry.IsLoaded(next))
        {
            monitor.Log($"In-game tests: the rest are from {next}", LogLevel.Info);
            AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
            helper.Events.GameLoop.UpdateTicked -= OnUpdateTicked;
            helper.Events.Display.RenderedWorld -= OnRenderedWorld;
            Environment.SetEnvironmentVariable(TurnEnv, next);
            return;
        }

        monitor.Log(
            $"In-game tests finished: {summary} ({report.Passed} passed, {report.Failed} failed, {report.Skipped} skipped). Exiting with {exitCode}.",
            exitCode == 0 ? LogLevel.Alert : LogLevel.Error
        );

        /// So the other game knows, and leaves too
        if (TwoPlayers.Enabled && Game1.server is not null)
        {
            Game1.server.stopServer();
            System.Threading.Thread.Sleep(1000);
        }

        /// Never let the game save: just leave.
        Environment.Exit(exitCode);
    }
}
#endif
