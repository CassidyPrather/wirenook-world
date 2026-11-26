#!/usr/bin/env python3
"""Lays the review stills (dist/world-review/*.png) out as contact sheets of six,
dist/world-review/sheets/sheet-N.png, so the whole world can be looked over in a
few pictures. Needs Pillow.

Usage: review-sheet.py [columns] [rows]
"""

import sys
from pathlib import Path

from PIL import Image, ImageDraw


def main():
    columns = int(sys.argv[1]) if len(sys.argv) > 1 else 3
    rows = int(sys.argv[2]) if len(sys.argv) > 2 else 2
    folder = Path("dist/world-review")
    stills = sorted(folder.glob("*.png"))
    if not stills:
        print("review-sheet: no stills; run WorldReview.Render first", file=sys.stderr)
        return 1

    out = folder / "sheets"
    out.mkdir(exist_ok=True)
    for old in out.glob("sheet-*.png"):
        old.unlink()

    width, height = 640, 360
    per = columns * rows
    for start in range(0, len(stills), per):
        sheet = Image.new("RGB", (columns * width, rows * height), (11, 12, 37))
        draw = ImageDraw.Draw(sheet)
        for index, still in enumerate(stills[start:start + per]):
            picture = Image.open(still).convert("RGB").resize((width, height), Image.LANCZOS)
            x, y = (index % columns) * width, (index // columns) * height
            sheet.paste(picture, (x, y))
            draw.rectangle((x, y, x + 8 * len(still.stem) + 8, y + 16), fill=(39, 20, 82))
            draw.text((x + 4, y + 2), still.stem, fill=(255, 249, 177))
        path = out / f"sheet-{start // per + 1}.png"
        sheet.save(path)
        print(path)
    return 0


if __name__ == "__main__":
    sys.exit(main())
