# To do

## Decide what to do with variation `-1`, and with extra properties on variations

Packs can list variation `-1` in the `ManualVariations` of a `texture.json`. It stands for the game's own look, so it has no image. We ignore it for now (see `ContentPackLoaderAsync.cs`). In the original mod a pack could use it for things like `ChanceWeight`: how often the normal look is picked at random.

The same question goes for extra properties on the other variations. What makes it hard is that they can be different for each season: every season can have its own `texture.json` for the same thing, so variation 0 can have other properties in winter than in summer. Is a property then of the skin, or of the skin in one season?
