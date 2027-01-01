"""Cuts the drawings out of the web game and puts them where Unity looks for them.

Usage: python tools/export_art.py <path to the web game's index.html>

A picture is only written when it is new or has changed, so Unity does not import the others again.
"""
import base64
import io
import json
import re
import sys
from pathlib import Path

from PIL import Image

ART = Path(__file__).parent.parent / "unity/Assets/Art/Resources/Art"
FOES = "goblin wolf orc bomber wraith archer ghoul ram shield gargoyle spider digger shaman troll weaver bull lancer bell sentry".split()
PLACES = "village forest mine ruins circle glacier lavas ash lairtroll lairweaver lairbull lairlancer lairbell lairsentry".split()
LAYERS = ["ground", "props", "frame"]


def write(name, data):
    target = ART / name
    if target.exists() and target.read_bytes() == data:
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(data)
    print("wrote", name)


def cut(page, sheet, folder, prefix):
    """One sheet with a grid of small pictures becomes one file for each."""
    layout = json.loads(re.search(r'"%s":(\{"w":\d+,"h":\d+,"names":\[[^]]*\])' % sheet, page).group(1) + "}")
    data = re.search(r"[,{]%s:\"([A-Za-z0-9+/=]{300,})\"" % sheet, page).group(1)
    image = Image.open(io.BytesIO(base64.b64decode(data))).convert("RGBA")
    width, height = layout["w"], layout["h"]
    columns = image.width // width
    for place, name in enumerate(layout["names"]):
        x, y = place % columns * width, place // columns * height
        old = ART / folder / f"{prefix}{name}.png"
        piece = image.crop((x, y, x + width, y + height))
        if old.exists() and Image.open(old).convert("RGBA").tobytes() == piece.tobytes():
            continue
        out = io.BytesIO()
        piece.save(out, "PNG", optimize=True)
        write(f"{folder}/{prefix}{name}.png", out.getvalue())


def main():
    page = Path(sys.argv[1]).read_text(encoding="utf8")
    cut(page, "icons", "Icons", "")
    cut(page, "faces", "Faces", "")
    for foe in FOES:
        data = re.search(r"[,{]%s:\"([A-Za-z0-9+/=]{300,})\"" % foe, page).group(1)
        write(foe + ".png", base64.b64decode(data))
    pictures = page[page.index("/*PIC*/const PIC="):]
    pictures = json.JSONDecoder().raw_decode(pictures[len("/*PIC*/const PIC="):])[0]
    for place in PLACES:
        for number, layers in enumerate(pictures[place]):
            for layer, data in zip(LAYERS, layers):
                write(f"{place}{number}_{layer}.png", base64.b64decode(data.split(",")[-1]))


if __name__ == "__main__":
    main()
