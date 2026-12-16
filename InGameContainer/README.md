# In-game tests in a container

Runs the game headless in a container, on Linux, to make a test save, to run the [in-game tests](../AlternativeTextures/InGameTests/README.md) without taking over your screen, and to [let a Claude model play](#let-a-claude-model-play). Every run is recorded to an mp4.

```bash
just make-test-save                     # prints the save's name, e.g. Paintbrush_456625948
just test-ingame-container Paintbrush_456625948
just test-ingame-container Paintbrush_456625948 Swatches   # only tests whose name contains "Swatches"
```

Without `just`: `InGameContainer/ingame.sh make-save` and `InGameContainer/ingame.sh test <save> [filter]`.

The tests of `AlternativeTexturesRandom` and `AlternativeTexturesOutfits` need that mod, which the other tests can't have:

```bash
EXTRA_MODS=AlternativeTexturesRandom InGameContainer/ingame.sh test <save> Random:
EXTRA_MODS=AlternativeTexturesOutfits InGameContainer/ingame.sh test <save> Outfits:
```

The multiplayer tests (`MultiplayerTests.cs`) need two players. This starts a second game, the guest, that joins the first. The host runs the tests and asks the guest what it sees:

```bash
PLAYERS=2 InGameContainer/ingame.sh test <save> "Two players"
```

The recording and log of the guest are in `.test-results/guest`.

With Pathoschild's Tractor Mod in `Mods/Local/TractorMod`, its garage and tractor are tested too:

```bash
EXTRA_MODS=TractorMod InGameContainer/ingame.sh test <save> Tractor:
```

Saves can be given by name (a folder in `.ingame/saves`) or as a path to a save folder.

## What you need

- `container-run-docker` (container-run) on your PATH.
- The **Linux** build of Stardew Valley with SMAPI installed, linked as `./stardew_install_symlink`.
- `Mods/Local/ContentPatcher` and `Mods/Local/SkipIntro` (Pathoschild's mods; both build from source with this repo's setup).
- `dotnet`. When it's itself in a container, set `DOTNET` to that command; it is run from the repo root.

## Output

| | |
|---|---|
| `.ingame/saves/<save>` | the saves that `make-save` made |
| `.ingame/savemaker-run/savemaker.mp4` | recording of making the save |
| `.test-results/results.json`, `smapi.log` | test results and the SMAPI log, as with `just test-ingame` |
| `.test-results/test.mp4` | recording of the test run |

The tests run against a copy of the save (`.ingame/test-saves`), so the original is never touched.

## The save

`make-save` starts a new game with one cabin, with the same mods as the tests. On the first morning it builds a Coop, Barn, Shed, Stable, Silo and Well, and puts the paint bucket and a few craftables and furniture in the inventory.

## Mouse and controller tests

- `Click:` tests use the real mouse through X (`xdotool`), so they only run in the container.
- `Controller:` tests play with a scripted controller only: walking, the toolbar, the tool and the menus. Run them on their own to start from the bed: `ingame.sh test <save> Controller`.

## Let a Claude model play

`play` starts the game on a save and lets a Claude model play it with a controller, towards a goal you describe. The model can only see and press what a player could: it has no files, code or other tools.

```bash
InGameContainer/ingame.sh play Paintbrush_456627630 \
  "Walk to the Barn and give it a different look with the Paint Bucket, then finish with a report."
InGameContainer/ingame.sh play Paintbrush_456627630 "<goal>" sonnet   # another model (default: haiku)
```

At the end it prints a summary: the outcome, cost, turns, tokens, the tools it used, the model's own report, and the Alternative Textures data of the buildings. Haiku painted the Barn in about 40 turns and 90 seconds, for about $0.02.

Everything about a session goes to `.ingame/play-<date>-<time>/`:

| | |
|---|---|
| `play.mp4` | recording of the game |
| `agent.jsonl` | everything the model said and did (`claude -p` stream-json) |
| `control/actions.jsonl` | every tool call, with how long it took |
| `control/report.txt`, `control/final-state.json` | the model's report and the game state when it finished |
| `smapi.log`, `game.log` | the SMAPI log and the game's console |

Settings, as environment variables:

| | |
|---|---|
| `MAX_TURNS` | stop the model after this many turns (default 150) |
| `MAX_BUDGET_USD` | stop the model when it has cost this much (default 3) |
| `PLAY_MODS` | play with these mods instead of Alternative Textures and its test packs: folders separated by `:`, each a mod or a folder of mods |

It also needs `claude` (Claude Code) on your PATH, logged in.

### Any mods, any save

`play` isn't tied to Alternative Textures. With `PLAY_MODS` it loads only the mods you give it (plus Game Control), and the save can be any save folder:

```bash
PLAY_MODS="Mods/Local/ContentPatcher:$HOME/my-mods" \
  InGameContainer/ingame.sh play ~/.config/StardewValley/Saves/Farm_123456789 "Water the crops next to the farmhouse."
```

The game always plays on a copy of the save, so the original is never changed.

### What the model gets

- The tools ([game-mcp.py](game-mcp.py)): `look` (a screenshot plus the game state), `state` (only the state), `press` (a controller button, a number of times), `stick` (hold the left stick in a direction for some milliseconds), `wait`, and `finish` (with a report).
- The game state, as JSON: the location, the player's tile and facing direction, the tile in front of them, the toolbar and the held item, the open menu (for Alternative Textures' menu: its options and which one has focus), exits, doors, buildings, and HUD messages.
- The system prompt [agent-prompt.md](agent-prompt.md): how the controls and the tile grid work.

The game clock stops between tool calls, so the time the model takes to think doesn't count in the game.

### Playing it from your own program

`ingame.sh serve <save> <out dir>` only starts the game, with the Game Control mod ([GameControl](GameControl/ModEntry.cs)). Any program can then play it through files in `<out dir>/control`:

1. Write a request to `request.json` (write to a temporary file and rename it): `{"id": 1, "kind": "press", "button": "x"}`. The kinds are `state`, `screenshot`, `press` (`button`, `times`), `stick` (`direction`, `ms`), `wait` (`ms`) and `quit`.
2. Wait for `response-1.json`: the game state after the request, and for a screenshot, the path of the png.

One request at a time. To use it as an MCP server in another agent: `python3 InGameContainer/game-mcp.py <out dir>/control`.

## Test textures

`make-swatch-pack.py` generates `Mods/Examples/[AT] Test Swatches`: striped textures with the variation number painted on, for the Coop, Shed and Cabin of that save and for the Keg. The `Swatches:` tests paint them on, slowly enough to see in the recording.

`make-villager-pack.py` generates `Mods/Examples/[AT] Example Villager`: two raincoats and a sweater for Abigail.
