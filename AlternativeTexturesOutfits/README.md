# Alternative Textures Outfits

Villagers wear something else every day, picked at random from your Alternative Textures packs. Some outfits are only for certain days, like a raincoat for when it rains. A look that you choose yourself (with the scissors, for example) goes first, until you pick "No choice" in the menu.

Change what it does in `config.json`, which appears after you start the game once:

| Setting | Default | |
|---|---|---|
| `IncludeNormalLook` | `true` | Whether their own look is one of the options, on days that no outfit is specially for |
| `NeverChange` | `[]` | Villagers that always keep their own look, for example `["Abigail"]` |
| `NeverPick` | `[]` | Ids of packs or skins to leave out, for example `["Author.SomePack"]` |

- In multiplayer, only the host needs this mod.
- Without this mod, everyone has their normal look again.

## For pack makers: which days is it for?

Every skin for a villager is an outfit, for any day in its `Seasons`. Add one of these to `Keywords` in `texture.json` to make it for certain days only:

| Keyword | |
|---|---|
| `Daily:Rain` | When it rains, also in a storm |
| `Daily:Snow` | When it snows |
| `Daily:Wind` | When leaves or petals blow around |
| `Daily:Sun` | None of the above |
| `Daily:Festival` | On the day of a festival |
| `Daily:Never` | Never by itself. Players can still choose it |

```json
"ManualVariations": [
  { "Id": 0, "Name": "Raincoat", "Keywords": ["Daily:Rain"] },
  { "Id": 1, "Name": "Red sweater" }
]
```

- With more than one, it's for any of those days.
- On a day that a villager has outfits for, they always wear one of those.
