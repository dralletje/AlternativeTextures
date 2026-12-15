#!/usr/bin/env python3
"""Generates Mods/Examples/[AT] Example Villager: raincoats for Abigail, as an example of skins for a villager.
All the art is drawn here; nothing comes from the game.

A villager's sheet has 4 sprites of 16x32 on a row. The first four rows are walking down, right, up and left. What
comes after that differs per villager (Abigail plays the flute there, for one); here those all just stand.

Portraits are 64x64, two on a row. A conversation picks one by its number: 0 neutral, 1 happy ($h), 2 sad ($s), 3 is
different for everyone ($u), 4 in love ($l), 5 angry ($a).

Run it again after changing it: python3 -I InGameContainer/make-villager-pack.py
"""
import json
import os
import shutil
import struct
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PACK = os.path.join(ROOT, "Mods", "Examples", "[AT] Example Villager")

# The size of the game's own sheet for Abigail
WIDTH, HEIGHT = 64, 448

# Coat: normal, light, dark
COATS = {
    "Green raincoat": ((74, 150, 84), (126, 196, 112), (44, 100, 72)),
    "Yellow raincoat": ((236, 184, 52), (252, 224, 120), (190, 126, 40)),
}
COLORS = {
    "o": (52, 30, 48),  # outline
    "S": (246, 200, 164),  # skin
    "s": (216, 150, 122),
    "E": (60, 40, 70),  # eyes
    "h": (126, 78, 168),  # hair
    "Y": (250, 244, 220),  # buttons
    "B": (90, 70, 110),  # boots
    # Only in the portraits
    "j": (86, 50, 124),  # dark hair
    "k": (164, 112, 204),  # light hair
    "W": (255, 255, 255),
    "G": (64, 150, 110),  # iris
    "R": (236, 140, 128),  # cheeks
    "M": (150, 60, 70),  # mouth
    "T": (120, 190, 240),  # tear
}

FRONT_HEAD = """
......oooo......
....ooHHHHoo....
...oHHHHCCCCo...
..oHHCCCCCCCCo..
..oHCChhhhCCCo..
..oCChhhhhhCCo..
..oChhSSSShhCo..
..oChSSSSSShCo..
..oChSESSEShCo..
..oChSESSEShCo..
..oChSSSSSShCo..
..oCChSssShCCo..
...occcccccco...
"""
BACK_HEAD = """
......oooo......
....ooHHHHoo....
...oHHHHCCCCo...
..oHHCCCCCCCCo..
..oHCCCCCCCCCo..
..oHCCCCCCCCCo..
..oHCCCCCCCCCo..
..oCCCCCCCCCCo..
..oCCCCCCCCCCo..
..oCCCCCCCCCCo..
..oCCCCCCCCCCo..
..oCCCccccCCCo..
...occcccccco...
"""
FRONT_BODY = """
...oHCCYYCCCo...
..oHCCCYYCCCCo..
..oHCcCCCCcCCo..
..oHCcCYYCcCCo..
..oHCcCCCCcCCo..
..oSScCYYCcSSo..
..oooCCCCCCooo..
....oCCCCCCo....
....occcccco....
"""
BACK_BODY = FRONT_BODY.replace("Y", "C")
FRONT_LEGS = """
....oBBooBBo....
....oBBooBBo....
....oBBooBBo....
....oBBooBBo....
....oooooooo....
"""
FRONT_STEP = """
....oBBooBBo....
....oBBooBBo....
....oBBooooo....
....oBBo........
....oooo........
"""
SIDE = """
......oooo......
....ooHHHHoo....
...oHHHCCCCCo...
...oHCCCCCCCo...
...oHCCCChhCo...
...oHCCChhhSo...
...oHCCChSSSo...
...oHCCChSESo...
...oHCCChSESo...
...oHCCCSSSSo...
...oHCCCCSSso...
....occcccco....
....oHCCCCCo....
....oHCCCCCo....
....oHCccCCo....
....oHCccCCo....
....oHCccCCo....
....oHCSSCCo....
....oCCooCCo....
....oCCCCCCo....
....occcccco....
"""
SIDE_LEGS = """
.....oBBBBo.....
.....oBBBBo.....
.....oBBBBo.....
.....oBBBBo.....
.....oooooo.....
"""
SIDE_STEP = """
....oBBBBBBo....
....oBBooBBo....
...oBBo..oBBo...
...oBBo..oBBo...
...oooo..oooo...
"""


def sprite(*parts, mirrored=False):
    """32 rows of 16 characters, standing on the bottom one"""
    rows = [row for part in parts for row in part.split()]
    assert all(len(row) == 16 for row in rows), rows
    rows = ["." * 16] * (31 - len(rows)) + rows + ["." * 16]
    return [row[::-1] for row in rows] if mirrored else rows


def sheet():
    mirrored_step = "\n".join(row[::-1] for row in FRONT_STEP.split())
    down = sprite(FRONT_HEAD, FRONT_BODY, FRONT_LEGS)
    up = sprite(BACK_HEAD, BACK_BODY, FRONT_LEGS)
    right, right_step = sprite(SIDE, SIDE_LEGS), sprite(SIDE, SIDE_STEP)
    left, left_step = sprite(SIDE, SIDE_LEGS, mirrored=True), sprite(SIDE, SIDE_STEP, mirrored=True)
    walking = [
        [down, sprite(FRONT_HEAD, FRONT_BODY, FRONT_STEP), down, sprite(FRONT_HEAD, FRONT_BODY, mirrored_step)],
        [right, right_step, right, right_step],
        [up, sprite(BACK_HEAD, BACK_BODY, FRONT_STEP), up, sprite(BACK_HEAD, BACK_BODY, mirrored_step)],
        [left, left_step, left, left_step],
    ]
    standing = [[down] * 4] * (HEIGHT // 32 - len(walking))
    return ["".join(sprite[y] for sprite in row) for row in walking + standing for y in range(32)]


def portrait(expression):
    """64 rows of 64 characters: the same raincoat, from closer by"""
    pixels = [["."] * 64 for _ in range(64)]

    def ellipse(x, y, rx, ry, color, where=lambda x, y: True):
        for py in range(64):
            for px in range(64):
                if ((px + 0.5 - x) / rx) ** 2 + ((py + 0.5 - y) / ry) ** 2 <= 1 and where(px, py):
                    pixels[py][px] = color

    def dots(color, *points):
        """Mirrored: points are on the left half"""
        for px, py in points:
            pixels[py][px] = pixels[py][63 - px] = color

    def line(color, *points):
        for px, py in points:
            pixels[py][px] = color

    # Shoulders, with the buttons
    ellipse(32, 70, 28, 21, "o")
    ellipse(32, 70, 27, 20, "C")
    ellipse(32, 70, 27, 20, "c", lambda x, y: x > 50)
    ellipse(32, 70, 27, 20, "H", lambda x, y: x < 13)
    for y in range(56, 64):
        for x in range(30, 34):
            pixels[y][x] = "Y" if y % 5 < 3 else "c"

    # Hood
    ellipse(32, 29, 25, 27, "o")
    ellipse(32, 29, 24, 26, "C")
    ellipse(32, 29, 24, 26, "c", lambda x, y: (x - 24) ** 2 + (y - 24) ** 2 > 28**2)
    ellipse(27, 24, 17, 19, "H", lambda x, y: (x - 30) ** 2 + (y - 28) ** 2 > 20**2)
    ellipse(32, 33, 19, 21, "c")
    ellipse(32, 33, 18, 20, "o")

    # Hair, and the face in it
    ellipse(32, 33, 17, 19, "h")
    ellipse(32, 33, 17, 19, "j", lambda x, y: x < 18 or x > 45 or y > 47)
    ellipse(32, 37, 12.5, 14, "s")
    ellipse(32, 36.5, 12, 13.5, "S")
    ellipse(32, 24, 15, 9, "h", lambda x, y: y < 27 + (x * 5 % 7) // 2)
    ellipse(28, 21, 8, 4, "k", lambda x, y: (x + y) % 5 != 0)

    # Eyes: open, or closed when happy
    if expression == "happy":
        dots("E", (23, 36), (24, 35), (25, 34), (26, 34), (27, 35), (28, 36))
    else:
        for y, row in enumerate(["EEEEEE", "EWGGWE", ".WGEW.", ".WGGW.", "..EE.."], 33):
            for x, color in enumerate(row, 23):
                if color != ".":
                    dots(color, (x, y))
    brows = {
        "neutral": [(23, 30), (24, 29), (25, 29), (26, 29), (27, 30)],
        "happy": [(23, 30), (24, 29), (25, 29), (26, 29), (27, 30)],
        "sad": [(23, 31), (24, 31), (25, 30), (26, 29), (27, 29)],
        "surprised": [(23, 29), (24, 28), (25, 28), (26, 28), (27, 29)],
        "love": [(23, 30), (24, 29), (25, 29), (26, 29), (27, 30)],
        "angry": [(23, 29), (24, 30), (25, 30), (26, 31), (27, 32)],
    }
    dots("j", *brows[expression])
    dots("s", (31, 41))

    # Mouth
    if expression in ("happy", "love"):
        line("M", *((x, 44) for x in range(28, 36)), *((x, 45) for x in range(29, 35)), *((x, 46) for x in range(30, 34)))
        line("W", *((x, 44) for x in range(29, 35)))
    elif expression == "surprised":
        line("M", *((x, y) for x in range(30, 34) for y in range(43, 47)))
    elif expression in ("sad", "angry"):
        line("M", (29, 46), (30, 45), (31, 45), (32, 45), (33, 45), (34, 46))
    else:
        line("M", (29, 44), (30, 45), (31, 45), (32, 45), (33, 45), (34, 44))
    if expression in ("happy", "love"):
        dots("R", (22, 40), (23, 40), (24, 40), (22, 41), (23, 41), (24, 41))
    if expression == "love":
        dots("R", (21, 40), (25, 40), (25, 41), (23, 42), (24, 42))
    if expression == "sad":
        line("T", (23, 39), (23, 40), (22, 41), (23, 41), (22, 42), (23, 42))
    return ["".join(row) for row in pixels]


EXPRESSIONS = ["neutral", "happy", "sad", "surprised", "love", "angry"]


def portraits():
    drawn = [portrait(expression) for expression in EXPRESSIONS]
    return [left + right for i in range(0, len(drawn), 2) for left, right in zip(drawn[i], drawn[i + 1])]


def write_png(path, rows, colors):
    raw = b"".join(b"\x00" + b"".join(bytes((*colors[c], 255)) if c != "." else bytes(4) for c in row) for row in rows)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n")
        file.write(chunk(b"IHDR", struct.pack(">IIBBBBB", len(rows[0]), len(rows), 8, 6, 0, 0, 0)))
        file.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        file.write(chunk(b"IEND", b""))


def write_json(path, data):
    with open(path, "w") as file:
        json.dump(data, file, indent=2)
        file.write("\n")


def main():
    if os.path.isdir(PACK):
        shutil.rmtree(PACK)
    folder = os.path.join(PACK, "Textures", "Abigail")
    os.makedirs(folder)
    write_json(
        os.path.join(PACK, "manifest.json"),
        {
            "Name": "[AT] Example Villager",
            "Author": "dralletje",
            "Version": "1.0.0",
            "Description": "Raincoats for Abigail, generated by InGameContainer/make-villager-pack.py.",
            "UniqueID": "dralletje.AT.ExampleVillager",
            "ContentPackFor": {"UniqueID": "PeacefulEnd.AlternativeTextures", "MinimumVersion": "1.0.0"},
        },
    )
    write_json(
        os.path.join(folder, "texture.json"),
        {
            "ItemName": "Abigail",
            "Type": "Character",
            "TextureWidth": WIDTH,
            "TextureHeight": HEIGHT,
            "ManualVariations": [{"Id": i, "Name": name, "Keywords": ["Raincoat"]} for i, name in enumerate(COATS)],
        },
    )
    for i, (coat, light, dark) in enumerate(COATS.values()):
        colors = {**COLORS, "C": coat, "H": light, "c": dark}
        write_png(os.path.join(folder, f"texture_{i}.png"), sheet(), colors)
        write_png(os.path.join(folder, f"portrait_{i}.png"), portraits(), colors)


if __name__ == "__main__":
    main()
