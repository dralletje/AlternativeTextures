#!/usr/bin/env python3
"""Generates Mods/Examples/[AT] Test Swatches: plain test textures (stripes in one color per
variation, with the variation number painted on) so you can see at a glance which variation is
applied, e.g. in a recording. All the art is drawn here; nothing comes from the game.

It covers what the other example packs don't: the Coop, Shed and Cabin (all on the save that
`InGameContainer/ingame.sh make-save` creates), split texture files for a building, Seasons on a
building, ManualVariations with names and keywords, all resource clumps but the stump, and animations
of things that old packs couldn't animate. Those have the number of the frame on them. The chest has gray
layers for the colors that players give it, with a band that keeps its own color.
Also has the garage and tractor of the Tractor Mod.

Run it again after changing it: python3 -I InGameContainer/make-swatch-pack.py
"""
import json
import os
import shutil
import struct
import sys
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PACK = os.path.join(ROOT, "Mods", "Examples", "[AT] Test Swatches")

# One color per variation: (stripe, between the stripes)
COLORS = [
    ((214, 69, 65), (240, 128, 110)),  # red
    ((52, 120, 198), (110, 170, 230)),  # blue
    ((70, 160, 80), (140, 210, 130)),  # green
    ((230, 170, 40), (250, 215, 120)),  # yellow
    ((140, 80, 180), (190, 150, 220)),  # purple
]
OUTLINE = (40, 30, 30)
DIGIT_COLOR = (255, 255, 255)

# 3x5 pixel digits
DIGITS = {
    "0": ["111", "101", "101", "101", "111"],
    "1": ["010", "110", "010", "010", "111"],
    "2": ["111", "001", "111", "100", "111"],
    "3": ["111", "001", "111", "001", "111"],
    "4": ["101", "101", "111", "001", "001"],
    "5": ["111", "100", "111", "001", "111"],
    "6": ["111", "100", "111", "101", "111"],
    "7": ["111", "001", "010", "010", "010"],
    "8": ["111", "101", "111", "101", "111"],
    "9": ["111", "101", "111", "001", "111"],
}


def swatch(width, height, variation):
    """One variation: diagonal stripes, an outline, and the number in the middle."""
    stripe, between = COLORS[variation % len(COLORS)]
    pixels = [[None] * width for _ in range(height)]
    for y in range(height):
        for x in range(width):
            pixels[y][x] = stripe if ((x + y) // 4) % 2 == 0 else between
    for x in range(width):
        pixels[0][x] = pixels[height - 1][x] = OUTLINE
    for y in range(height):
        pixels[y][0] = pixels[y][width - 1] = OUTLINE

    # The number, as big as fits in half the width / height (at least 1 pixel per dot)
    text = str(variation)
    scale = max(1, min(width // (4 * len(text) * 2), height // (6 * 2)))
    text_width = (4 * len(text) - 1) * scale
    left = (width - text_width) // 2
    top = (height - 5 * scale) // 2
    for i, char in enumerate(text):
        for row, bits in enumerate(DIGITS[char]):
            for col, bit in enumerate(bits):
                if bit != "1":
                    continue
                for dy in range(scale):
                    for dx in range(scale):
                        x = left + (i * 4 + col) * scale + dx
                        y = top + row * scale + dy
                        if 0 <= x < width and 0 <= y < height:
                            pixels[y][x] = DIGIT_COLOR
    return pixels


def chest(folder, model):
    """A chest for the player's colors. Returns its folder, the sprites of a variation, and its layers."""
    texture(folder, {**model, "TextureWidth": 16, "TextureHeight": 32, "Variations": 2, "Keywords": ["Swatch"]}, 2, split=True)

    def skin(variation):
        sprites = [swatch(16, 32, variation + number) for number in range(6)]
        return [[p for s in sprites for p in s[y]] for y in range(32)]

    def gray(y):
        return (0, 0, 0, 0) if y < 8 else (230, 230, 230) if y % 4 < 2 else (190, 190, 190)

    def over(sprite, y, color):
        # The game only takes the last 11 rows of the first one
        return color if (y >= 28 if sprite == 0 else 14 <= y < 17) else (0, 0, 0, 0)

    def layers(variation):
        color = COLORS[variation][1]
        return [[gray(y)] * 16 * 6 for y in range(32)] + [[over(x // 16, y, color) for x in range(16 * 6)] for y in range(32)]

    return os.path.join(PACK, "Textures", folder), skin, layers


def split_chest():
    """Only the first variation has layers."""
    path, skin, layers = chest("Craftables/Chest", {"ItemName": "Chest", "Type": "Craftable"})
    for variation in range(2):
        write_png(os.path.join(path, f"texture_{variation}.png"), skin(variation))
    write_png(os.path.join(path, "texture_0_Colored.png"), layers(0))


def stacked_chest():
    path, skin, layers = chest("Craftables/Big Stone Chest", {"ItemName": "Big Stone Chest", "Type": "Craftable"})
    for variation in range(2):
        os.remove(os.path.join(path, f"texture_{variation}.png"))
    write_png(os.path.join(path, "texture.png"), skin(0) + skin(1))
    write_png(os.path.join(path, "texture_Colored.png"), layers(0) + layers(1))


def write_png(path, pixels):
    height, width = len(pixels), len(pixels[0])
    raw = b"".join(b"\x00" + b"".join(bytes(p if len(p) == 4 else (*p, 255)) for p in row) for row in pixels)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9))
    png += chunk(b"IEND", b"")
    with open(path, "wb") as file:
        file.write(png)


def texture(folder, model, variations, split=False):
    """Writes texture.json and either one texture.png (variations stacked) or texture_N.png files."""
    path = os.path.join(PACK, "Textures", folder)
    os.makedirs(path, exist_ok=True)
    with open(os.path.join(path, "texture.json"), "w") as file:
        json.dump(model, file, indent=2)
        file.write("\n")
    width, height = model["TextureWidth"], model["TextureHeight"]
    if split:
        for variation in range(variations):
            write_png(os.path.join(path, f"texture_{variation}.png"), swatch(width, height, variation))
    else:
        stacked = [row for variation in range(variations) for row in swatch(width, height, variation)]
        write_png(os.path.join(path, "texture.png"), stacked)


def animation(folder, model, frames, duration, paint_mask=False):
    """One variation that moves: its frames next to each other, each with a color and number."""
    width, height = model["TextureWidth"], model["TextureHeight"]
    steps = [{"Frame": frame, "Duration": duration} for frame in range(frames)]
    texture(folder, {**model, "Variations": 1, "Keywords": ["Swatch"], "Animation": steps}, 1)
    images = []
    for frame in range(frames):
        images.append(swatch(width, height, frame))
        if paint_mask:
            # Red is what the first color of the painting menu goes over: here the bottom half
            images.append([[(255, 0, 0) if y >= height // 2 else (0, 0, 0)] * width for y in range(height)])
    pixels = [[pixel for image in images for pixel in image[y]] for y in range(height)]
    write_png(os.path.join(PACK, "Textures", folder, "texture.png"), pixels)


def main():
    if os.path.isdir(PACK):
        shutil.rmtree(PACK)
    os.makedirs(PACK)
    with open(os.path.join(PACK, "manifest.json"), "w") as file:
        json.dump(
            {
                "Name": "[AT] Test Swatches",
                "Author": "dralletje",
                "Version": "1.0.0",
                "Description": "Striped test textures with the variation number on them, generated by InGameContainer/make-swatch-pack.py.",
                "UniqueID": "dralletje.AT.TestSwatches",
                "ContentPackFor": {"UniqueID": "PeacefulEnd.AlternativeTextures", "MinimumVersion": "1.0.0"},
            },
            file,
            indent=2,
        )
        file.write("\n")

    # Sizes are the vanilla textures' (SAVEMAKER_BUILDING_SIZES in SaveMaker/ModEntry.cs prints them)
    texture(
        "Buildings/Coop",
        {"ItemName": "Coop", "Type": "Building", "TextureWidth": 96, "TextureHeight": 128, "Variations": 3, "Keywords": ["Swatch"]},
        3,
    )
    texture(
        "Buildings/Shed",
        {"ItemName": "Shed", "Type": "Building", "TextureWidth": 112, "TextureHeight": 128, "Variations": 2, "Keywords": ["Swatch"]},
        2,
        split=True,
    )
    texture(
        "Buildings/Cabin",
        {
            "ItemName": "Cabin",
            "Type": "Building",
            "TextureWidth": 240,
            "TextureHeight": 112,
            "Variations": 2,
            "Seasons": ["Spring", "Summer"],
            "Keywords": ["Swatch"],
        },
        2,
    )
    texture(
        "Craftables/Keg",
        {
            "ItemName": "Keg",
            "Type": "Craftable",
            "TextureWidth": 16,
            "TextureHeight": 32,
            "ManualVariations": [
                {"Id": 0, "Name": "Red Keg", "Keywords": ["Red"]},
                {"Id": 1, "Name": "Blue Keg", "Keywords": ["Blue"]},
                {"Id": 2, "Name": "Green Keg", "Keywords": ["Green"]},
                {"Id": 3, "Name": "Yellow Keg", "Keywords": ["Yellow"]},
            ],
            "Keywords": ["Swatch"],
        },
        4,
    )
    # For the Tractor Mod, with the name its garage had in older versions: packs still use that
    texture(
        "Buildings/Tractor Garage",
        {"ItemName": "Tractor Garage", "Type": "Building", "TextureWidth": 64, "TextureHeight": 96, "Variations": 2, "Keywords": ["Swatch"]},
        2,
    )
    texture(
        "Characters/Tractor",
        {"ItemName": "Tractor", "Type": "Character", "TextureWidth": 224, "TextureHeight": 128, "Variations": 2, "Keywords": ["Swatch"]},
        2,
    )

    # The last one is how a clump that isn't one of the game's is called: its spritesheet and the number in there
    for name in [
        "Mine Rock 1", "Mine Rock 2", "Mine Rock 3", "Mine Rock 4", "Quarry Boulder",
        "Green Rain Bush 1", "Green Rain Bush 2", "TileSheets/Objects_2_20",
    ]:
        texture(
            f"Resource Clumps/{name.replace('/', ' ')}",
            {"ItemName": name, "Type": "ResourceClump", "TextureWidth": 32, "TextureHeight": 32, "Variations": 2, "Keywords": ["Swatch"]},
            2,
        )

    split_chest()
    stacked_chest()

    animation("Animated/Preserves Jar", {"ItemName": "Preserves Jar", "Type": "Craftable", "TextureWidth": 16, "TextureHeight": 32}, 4, 300)
    animation(
        "Animated/Bee House",
        {"ItemName": "Bee House", "Type": "Craftable", "TextureWidth": 16, "TextureHeight": 32, "AnimateInSync": True},
        4,
        300,
    )
    animation("Animated/Mahogany", {"ItemName": "Mahogany", "Type": "Tree", "TextureWidth": 48, "TextureHeight": 160}, 3, 300)
    animation("Animated/Crystal Floor", {"ItemName": "Crystal Floor", "Type": "Flooring", "TextureWidth": 64, "TextureHeight": 64}, 3, 300)
    animation("Animated/Goat", {"ItemName": "Goat", "Type": "Character", "TextureWidth": 128, "TextureHeight": 160}, 3, 300)
    animation(
        "Animated/Big Shed",
        {"ItemName": "Big Shed", "Type": "Building", "TextureWidth": 112, "TextureHeight": 128},
        3,
        300,
        paint_mask=True,
    )
    print(f"Wrote {os.path.relpath(PACK, ROOT)}", file=sys.stderr)


main()
