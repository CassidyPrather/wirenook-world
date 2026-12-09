#!/usr/bin/env python3
"""Copy the contact tester's menu icons in, for the range's stations to show.

    python scripts/range-icons.py

From net.wirenook.assets (CASS_ASSETS, default ../wirenook-assets, beside this module): its
Icons/ are the avatars' own menu icons (AGPL-3.0-or-later). Written to
Packages/net.wirenook.world/Textures/range/, at most 256 pixels across.
"""
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.environ.get("CASS_ASSETS", os.path.join(HERE, "..", "..", "wirenook-assets"))
ICONS = os.path.join(ASSETS, "Packages", "net.wirenook.assets", "Icons")
OUT = os.path.join(HERE, "..", "Packages", "net.wirenook.world", "Textures", "range")
NAMES = ["contacts", "tester", "tester-fire", "shot-dart", "shot-floater", "shot-lob", "trait-ammunition"]


def main():
    os.makedirs(OUT, exist_ok=True)
    for name in NAMES:
        picture = Image.open(os.path.join(ICONS, name + ".png")).convert("RGBA")
        if picture.width > 256:
            picture = picture.resize((256, round(picture.height * 256 / picture.width)), Image.LANCZOS)
        picture.save(os.path.join(OUT, name + ".png"), optimize=True)
    sys.stdout.write(f"range-icons: {len(NAMES)} icons from {ICONS}\n")


if __name__ == "__main__":
    main()
