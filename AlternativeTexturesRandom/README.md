# Alternative Textures Random

Gives new things in your world a random skin from your Alternative Textures packs: trees, fruit trees, crops, grass, artifact spots, large stumps and rocks, farm animals and monsters. What was already there when you load your save stays as it is, and so does everything you painted.

Change what it does in `config.json`, which appears after you start the game once:

| Setting | Default | |
|---|---|---|
| `Trees`, `FruitTrees`, `Crops`, `Grass`, `ArtifactSpots`, `ResourceClumps`, `FarmAnimals`, `Monsters` | `true` | What gets a random skin |
| `Objects`, `Furniture`, `Flooring`, `Buildings` | `false` | The same, for what you place yourself |
| `IncludeNormalLook` | `true` | Whether the game's own look is one of the options |
| `NeverPick` | `[]` | Ids of packs or skins to leave out, for example `["Author.SomePack"]` |

- `ResourceClumps` are large stumps, logs and boulders, and the large rocks in the mines. Giant crops are part of `Crops`.
- It only picks skins that are for the current season. When that season is over, the thing has its normal look again.
- Without this mod, everything it gave a skin looks normal again. What you painted stays.
- In multiplayer, only the host needs this mod.
