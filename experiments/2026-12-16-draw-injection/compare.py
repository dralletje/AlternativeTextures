"""Which sprites are different from the game's, apart from the texture and the place in it?

python3 -I compare.py draws.json [--all]
"""
import json
import re
import sys

PARTS = re.compile(r"^(.*?) \{X:(-?\d+) Y:(-?\d+) Width:(\d+) Height:(\d+)\} (.*)$")
data = json.load(open(sys.argv[1]))


def parts(sprites):
    return [PARTS.match(sprite).groups() for sprite in sprites]


def same(game, skinned):
    """Same sprites in the same places. Those of the thing itself can have another texture."""
    return len(game) == len(skinned) and all(
        a[3:] == b[3:] and (a[:3] == b[:3] or "SKIN/" in b[0]) for a, b in zip(game, skinned)
    )


def places(sprites):
    return [sprite[1:5] for sprite in sprites if "SKIN/" in sprite[0]]


groups = {}
for name in data["vanilla"]:
    game, untouched, ours, injected = (parts(data[kind][name]) for kind in ("vanilla", "untouched", "ours", "injected"))
    if game != untouched:
        print("INJECTION CHANGES THIS WITHOUT A SKIN:", name)
    result = (
        "copy is like the game" if same(game, ours) else "copy differs",
        "injected is like the game" if same(game, injected) else "injected differs",
        "same parts of the skin" if places(ours) == places(injected) else "other parts of the skin",
    )
    groups.setdefault(result, []).append(name)
    if "--all" in sys.argv and result[2].startswith("other"):
        for kind in ("vanilla", "ours", "injected"):
            print(f"{name}, {kind}:", *data[kind][name], sep="\n    ")

for result, names in sorted(groups.items(), key=lambda group: -len(group[1])):
    print(f"{len(names)}: {', '.join(result)}\n    {', '.join(names)}")
print("Draw calls that were replaced:", data["calls"])
