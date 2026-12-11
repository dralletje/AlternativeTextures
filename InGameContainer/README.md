# In-game tests in a container

Runs the game headless in a container, on Linux, to make a test save and to run the [in-game tests](../AlternativeTextures/InGameTests/README.md) without taking over your screen. Every run is recorded to an mp4.

```bash
just make-test-save                     # prints the save's name, e.g. Paintbrush_456625948
just test-ingame-container Paintbrush_456625948
just test-ingame-container Paintbrush_456625948 Swatches   # only tests whose name contains "Swatches"
```

Without `just`: `InGameContainer/ingame.sh make-save` and `InGameContainer/ingame.sh test <save> [filter]`.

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

## Test textures

`make-swatch-pack.py` generates `Mods/Examples/[AT] Test Swatches`: striped textures with the variation number painted on, for the Coop, Shed and Cabin of that save and for the Keg. The `Swatches:` tests paint them on, slowly enough to see in the recording.
