# Copy the game's draw code, or let the game draw with another texture?

## Question

Most draw patches are a copy of the game's draw method that uses the skin's texture. For which things would it be easier to let the game draw, and only swap the texture?

## Setup

Stardew Valley 1.6 with SMAPI, in the container of `InGameContainer/`, with the save the in-game tests use. It runs in the game because the game's own draw methods are what's measured.

The scripts are for commit e9e9317. After that, the mod itself started doing this (`SpriteSwap.cs`), so there are no copies left to compare with for most things.

## Method

```bash
bash experiments/2026-12-16-draw-injection/run.sh <save>
```

- `Injection.cs` changes every `SpriteBatch.Draw` in 19 draw methods of the game into a call that first asks: is this sprite the thing's own? If so, it draws the same part of the skin. It also takes away the mod's own patches of those methods.
- `DrawComparison.cs` draws 131 things four ways (copied and injected, each without and with a skin) on the same tile, at the same time and with the same random numbers, and writes down every sprite.
- `compare.py` compares position, size, color, rotation and depth with the game's. `--all` prints the cases where copy and injection use other parts of the skin.

`run.sh` puts the code in the test build only while it runs. Buildings and creatures aren't in it.

## Results

Without a skin, injection changes nothing in any of the 131 cases.

The freshly planted furniture and the dead crop don't show a skin either way. With a skin, injection puts every sprite where the game does in all 131. The copies do so in 106. In the other 25 the copy has fallen behind the game, or does something else on purpose:

| Thing | What the copy does |
| --- | --- |
| Sprinkler with an attachment | The attachment isn't drawn |
| Garden pot (5 cases) | Always drawn as if fertilized |
| Crab pot | Water is drawn over it on land too |
| Torch | Glow in the wrong place, and on top of everything |
| Cookout kit, lit | The whole sprite twice, instead of only its front over the flames |
| Seed spot | Doesn't move, and has a shadow |
| Giant crop | One pixel row short, and sorted too far back |
| Colored crops | The colored layer is sorted too far to the front |
| Stones, twigs, weeds, sprinklers and other small items | Sorted a bit too far to the front |
| Colored chests | The color isn't used (skins have no layer for it) |
| Jack-o-lantern | Drawn one tile higher: room for taller art |

Time to draw a furnace:

| | Without a skin | With a skin |
| --- | --- | --- |
| Copied | 0.34 us | 1.35 us |
| Injected | 0.30 us | 1.79 us |

Code: `Injection.cs` is about 160 lines for all of these. The 17 patch files it stands in for have about 3100, which includes some things that aren't drawing.

What injection has to know per kind of thing is where a sprite is in the skin. That's easy when a pack's layout is the game's, and needs a special case when it isn't:

- **Easy:** machines and other big craftables, small items, furniture, beds, fish tanks, crops, giant crops, clumps, grass, fruit trees, phone, wood chipper, garden pot.
- **One small rule:** fences (a gate's sprites start at 128 in the game's sheet), bushes, artifact spot, the loom's thread (on another sheet in the game), torch (its ash is on the same sheet), crab pot (its catch can be right next to it on the sheet).
- **Needs a choice about the pack's layout:** colored chests, the cookout kit's front, seed spot, jack-o-lantern with taller art, and the mannequin (the game has a sprite per direction, the copy always uses the first).

## Conclusions

- Injection is the better choice for nearly everything here: less code, and it follows the game when the game changes.
- The copy is easier only where a skin is meant to look different from how the game puts it together: colored chests and the jack-o-lantern.
- Trees and paths already give the game another texture, which is simpler still. That works when a thing has a texture of its own and packs use the same layout.

Open:

- `Injection.cs` doesn't do animated skins, or items whose sprite changed since they were painted (`ALTERNATIVE_TEXTURE_SHEET_ID`).
- Not tried: buildings, shipping bins, creatures, and other mods that change the same draw methods. A copy skips the changes those mods make inside the method, and injection should keep them.
- The skins here are blank and have room for every sprite. Real packs should be looked at before switching, the mannequin and the wood chipper first (there the copy starts one pixel higher in the skin).
