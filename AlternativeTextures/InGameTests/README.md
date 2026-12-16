# In-game tests

Scripted checks that run inside the real game, with real content packs, Harmony patches and a GPU.

```bash
just test-ingame <SaveFolderName>             # e.g. just test-ingame Farm_123456789
just test-ingame <SaveFolderName> GridMenu    # only tests whose name contains "GridMenu"
```

On Linux you can also run them headless in a container, recorded to an mp4: see [InGameContainer](../../InGameContainer/README.md).

What it does:

1. Builds the `InGameTests` configuration. This compiles in the code from this folder (other builds leave it out) and deploys it to `./.test-mods`, so `./Mods` is never touched.
2. Copies in Content Patcher, the `[CP]` Alternative Textures pack and `Mods/Examples/*`, so every run starts from the same mod set.
3. Starts SMAPI with `--mods-path .test-mods`. The runner (`TestRunner` in `incubator/Dral.Stardew.InGameTests`) loads the save, waits until the player can move, and runs each test. It then writes `.test-results/results.json` and quits with exit code 0 (all passed), 1 (something failed) or 2 (harness problem or timeout).
4. Prints the results, plus any other ERROR/WARN lines from the SMAPI log (copied to `.test-results/smapi.log`).

The game is never saved, so the save stays as it was. Tests undo their own changes through `ctx.Defer`. A run takes over the game window and mouse for a minute or two, and overwrites `SMAPI-latest.txt`.

## Writing a test

A test is an iterator: it does something, then `yield return`s a `Wait` to let the game run.

```cs
static IEnumerable<Wait> MyTest(TestContext ctx)
{
    var obj = PlaceObject(ctx, "(BC)13"); // removed again after the test
    IPaintable.From(obj).ApplyTexture(...);
    yield return Wait.Draws(5);                      // let the draw patches run
    ctx.Equal(expected, actual, "what this checks");
}
```

- Waits: `Wait.Ticks(n)`, `Wait.Draws(n)`, `Wait.Until(condition, "what")`, `Wait.DuringDraw(action)` (runs `action` inside a world draw, with the game's render target bound).
- `throw ctx.Skip("why")` skips a test when the save doesn't have what it needs, e.g. no stable.
- Any exception thrown with mod code on the stack while a test runs fails that test, even when the game swallows it.

Register new test groups in `AllTests.cs`.

The paint tools have their own tests in `AlternativeTexturesPaintTools/InGameTests`, which run in the same game after these. `Shared/` is compiled into both mods.
