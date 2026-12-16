#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Network;

namespace AlternativeTextures.InGameTests;

/// Tests with two games that are connected to each other (`PLAYERS=2 ingame.sh test`). The host runs the tests, and asks
/// the other game, the guest, to call a method of `questions` and send back what it returns.
sealed class TwoPlayers(IModHelper helper, IMonitor monitor, Type questions)
{
    sealed record Question(int Id, string Method, string[] Args);

    sealed record Answer(int Id, string? Value, string? Error);

    /// The tests are for two players
    public static bool Enabled => Environment.GetEnvironmentVariable("AT_TEST_PLAYERS") == "2";

    /// This is the game that joins the other
    public static bool IsGuest => Environment.GetEnvironmentVariable("AT_TEST_GUEST") == "1";

    static TwoPlayers shared = null!;

    readonly IModHelper helper = helper;
    readonly Dictionary<int, Answer> answers = [];
    int lastId = 0;

    public void Start()
    {
        shared = this;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
        if (IsGuest)
            helper.Events.GameLoop.UpdateTicked += (_, _) => TickGuest();
    }

    void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != helper.ModRegistry.ModID)
            return;
        if (e.Type == nameof(Answer))
        {
            var answer = e.ReadAs<Answer>();
            answers[answer.Id] = answer;
        }
        else if (e.Type == nameof(Question) && IsGuest)
        {
            var question = e.ReadAs<Question>();
            helper.Multiplayer.SendMessage(Reply(question), nameof(Answer), [helper.ModRegistry.ModID]);
        }
    }

    Answer Reply(Question question)
    {
        try
        {
            return new(question.Id, (string?)questions.GetMethod(question.Method)!.Invoke(null, [.. question.Args]), null);
        }
        catch (Exception error)
        {
            return new(question.Id, null, $"{question.Method}({string.Join(", ", question.Args)}): {error.InnerException ?? error}");
        }
    }

    ///////////////////////////////////////////////////////////////

    /// Ask the guest once. `then` gets what it returned.
    public static IEnumerable<Wait> Ask(Action<string?> then, string method, params string[] args)
    {
        var id = ++shared.lastId;
        shared.helper.Multiplayer.SendMessage(new Question(id, method, args), nameof(Question), [shared.helper.ModRegistry.ModID]);
        yield return Wait.Until(() => shared.answers.ContainsKey(id), $"the guest to answer {method}({string.Join(", ", args)})");
        shared.answers.Remove(id, out var answer);
        if (answer!.Error is { } error)
            throw new TestFailedException($"On the guest, {error}");
        then(answer.Value);
    }

    public static IEnumerable<Wait> Tell(string method, params string[] args) => Ask(_ => { }, method, args);

    /// Keep asking until it's what it should be: it takes a moment before a change arrives
    public static IEnumerable<Wait> GuestGets(TestContext ctx, string? expected, string what, string method, params string[] args)
    {
        string? last = null;
        for (var tries = 0; tries < 40; tries++)
        {
            foreach (var wait in Ask(answer => last = answer, method, args))
                yield return wait;
            if (last == expected)
                yield break;
            yield return Wait.Ticks(10);
        }
        ctx.Equal(expected, last, $"{what}, for the guest");
    }

    /// The same for this side
    public static IEnumerable<Wait> HostGets(TestContext ctx, string? expected, string what, Func<string?> get)
    {
        for (var tries = 0; tries < 40 && get() != expected; tries++)
            yield return Wait.Ticks(10);
        ctx.Equal(expected, get(), $"{what}, for the host");
    }

    ///////////////////////////////////////////////////////////////

    FarmhandMenu? joining;
    int ticks = 0;
    bool chosen = false;
    bool joined = false;

    void TickGuest()
    {
        ticks++;
        if (joined)
        {
            /// The host is done
            if (!Context.IsWorldReady || Game1.client is null or { timedOut: true })
                Environment.Exit(0);
            return;
        }
        if (Context.IsWorldReady)
        {
            monitor.Log("Guest: joined", LogLevel.Alert);
            joined = true;
            return;
        }
        if (chosen)
            return;

        if (joining?.client.availableFarmhands?.FirstOrDefault() is { } farmer)
        {
            monitor.Log("Guest: connected, choosing a farmhand", LogLevel.Alert);
            chosen = true;
            /// Otherwise the menu to make one opens
            farmer.Name = farmer.displayName = "Guest";
            farmer.favoriteThing.Value = "Textures";
            farmer.isCustomized.Value = true;
            new FarmhandMenu.FarmhandSlot(joining, farmer).Activate();
            return;
        }

        /// The host can still be loading: then nothing answers, and the game only asks once
        var connected = joining is not null && joining.client.serverName != "???";
        if (Game1.activeClickableMenu is TitleMenu && ticks % 300 == 60 && !connected)
        {
            var multiplayer = helper.Reflection.GetField<Multiplayer>(typeof(Game1), "multiplayer").GetValue();
            joining = new FarmhandMenu(multiplayer.InitClient(new LidgrenClient("127.0.0.1")));
            TitleMenu.subMenu = joining;
        }
    }
}
#endif
