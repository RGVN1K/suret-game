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
CROWD = "goblin wolf orc bomber wraith archer ghoul ram shield gargoyle digger shaman".split()
BOSSES = """troll weaver bull lancer bell sentry quiver stag undertow mirror hush glass tax gilt mole arms puppet paper mask second lone masters fists client
daughter jars unpaid tribe winter redself hangman oathless blind waiter flood lampless sewn cleaner evergreen""".split()
HELPERS = "spider crumb teddy jar recall scrap peg kin".split()
PLACES = "village forest mine ruins circle glacier lavas ash".split() + ["lair" + boss for boss in BOSSES]
SMALL_PROPS = ["lamp", "lamplit"]
LAYERS = ["ground", "props", "frame"]


def write(name, data):
    target = ART / name
    if target.exists() and target.read_bytes() == data:
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(data)
    print("wrote", name)


def cut(page, sheet, folder, prefix, only=None):
    """One sheet with a grid of small pictures becomes one file for each."""
    layout = {"w": 56, "h": 64, **json.loads(re.search(r'"%s":(\{(?:"w":\d+,"h":\d+,)?"names":\[[^]]*\])' % sheet, page).group(1) + "}")}   # props have no size of their own
    data = re.search(r"[,{]%s:\"([A-Za-z0-9+/=]{300,})\"" % sheet, page).group(1)
    image = Image.open(io.BytesIO(base64.b64decode(data))).convert("RGBA")
    width, height = layout["w"], layout["h"]
    columns = image.width // width
    for place, name in enumerate(layout["names"]):
        if only and name not in only:
            continue
        x, y = place % columns * width, place // columns * height
        old = ART / folder / f"{prefix}{name}.png"
        piece = image.crop((x, y, x + width, y + height))
        if old.exists() and Image.open(old).convert("RGBA").tobytes() == piece.tobytes():
            continue
        out = io.BytesIO()
        piece.save(out, "PNG", optimize=True)
        write(f"{folder}/{prefix}{name}.png", out.getvalue())


def write_looks(page):
    """How the frames of a sheet are laid out: the crowd is known by heart, the bosses and those who belong to them are read from here."""
    models = json.JSONDecoder().raw_decode(page[page.index("const MODEL=") + len("const MODEL="):])[0]
    looks = [{"kind": kind, "width": m["w"], "height": m["h"], "feetX": m["fx"], "feetY": m["fy"],
              "clips": [{"name": name, "first": a[0], "count": a[1], "speed": a[2]} for name, a in m["anim"].items()]}
             for kind, m in ((kind, models[kind]) for kind in BOSSES + HELPERS)]
    blood = dict(re.findall(r'(\w+):"#([0-9a-f]{6})"', re.search(r"const BLOOD=\{([^}]*)\}", page).group(1)))
    bloods = [{"kind": kind, "color": color} for kind, color in sorted(blood.items())]
    write("looks.json", (json.dumps({"looks": looks, "bloods": bloods}, indent=1) + "\n").encode())


def main():
    page = Path(sys.argv[1]).read_text(encoding="utf8")
    cut(page, "icons", "Icons", "")
    cut(page, "faces", "Faces", "")
    cut(page, "props2", ".", "prop_", SMALL_PROPS)
    write_looks(page)
    for foe in CROWD + BOSSES + HELPERS:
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
