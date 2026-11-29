#!/usr/bin/env python3
"""The avatar hall's pictures: the feature table at its door and the menu boards in its bays.

    scripts/hall-pictures.py                  draw them again from what Packages/net.wirenook.world holds
    scripts/hall-pictures.py --take ROOT      first copy the inputs from the cass-avatar checkout at ROOT

(`scripts/world.sh features` runs the second.) Nothing here is drawn by hand: the table comes from
Spec/features.json, which cass-avatar writes from what each public variant carries, and the boards
from Spec/menus.json, each avatar's expressions menu as built, through Spec/tutorials.json, which
names the submenus to show. Every string is measured against the box it goes in and made smaller
until it fits.

Writes Textures/feature-table.png (2048 x 1024), Textures/menu-boards.png (2048 x 2048, five boards
across and four down), Textures/credit-bunny.png (the plaque on the bunny's plinth) and Spec/hall-pictures.txt, the hash of what they were drawn from, which
WorldChecks compares with the inputs so that a build whose pictures are older than its data fails.
"""
import argparse
import hashlib
import json
import pathlib
import shutil
import sys

from PIL import Image, ImageDraw, ImageFont

WORLD = pathlib.Path(__file__).resolve().parent.parent
PACKAGE = WORLD / "Packages/net.wirenook.world"
SPEC = PACKAGE / "Spec"
TEXTURES = PACKAGE / "Textures"
# Unity skips folders whose name ends in "~": the inputs live here, out of the build.
INPUTS = PACKAGE / "Textures~/hall"

# The inputs WorldChecks hashes, in this order, with line endings made \n first.
HASHED = ["Spec/features.json", "Spec/menus.json", "Spec/tutorials.json", "Spec/pedestals.json"]

PALETTE = {
    "ice": "#d7fbff", "ink": "#271452", "violet": "#6d2c95", "lavender": "#b9a8ff", "banana": "#fff9b1",
    "panel": "#e7fcff", "blue": "#365fc6", "orange": "#ff6600", "pink": "#ffd6f5", "lilac": "#d7dae6",
}

BOARD_COLUMNS, BOARD_ROWS = 5, 4
# A column's name where its features' own names, joined, would be too long to stand on end.
SHORT = {
    "locomotion": "Walk and run", "megaphone": "Pointer, megaphone, notices", "flashlight": "Flashlight",
    "lantern": "Real lantern", "contacts": "Reactions, afflictions", "contact-kit": "Tester and shield",
    "game-master": "Tragedian's kit", "info": "Animation probe", "beacon": "Beacon and compass",
}
KINDS = {"Toggle": "switch", "Button": "button", "RadialPuppet": "dial", "SubMenu": "menu",
         "TwoAxisPuppet": "stick", "FourAxisPuppet": "stick"}


def stamp() -> str:
    digest = hashlib.sha256()
    for name in HASHED:
        digest.update((PACKAGE / name).read_bytes().replace(b"\r\n", b"\n"))
    return digest.hexdigest()


def take(root: pathlib.Path) -> None:
    """Copies what the hall shows from a cass-avatar checkout into this package."""
    assets = root / "modules/wirenook-assets/Packages/net.wirenook.assets"
    shutil.copyfile(root / "docs/features.json", SPEC / "features.json")
    shutil.copyfile(root / "docs/menus.json", SPEC / "menus.json")
    for folder in ("avatars", "icons", "menu-icons", "fonts"):
        target = INPUTS / folder
        if target.exists():
            shutil.rmtree(target)
        target.mkdir(parents=True)

    features = json.loads((SPEC / "features.json").read_text(encoding="utf-8"))
    for variant in features["variants"]:
        cutout = root / "dist/thumbnail" / (variant["slug"] + "-cutout.png")
        if not cutout.exists():
            sys.exit(f"hall-pictures: no cut-out for {variant['slug']} at {cutout}; upload or render its thumbnail first")
        picture = Image.open(cutout).convert("RGBA")
        picture.thumbnail((256, 256), Image.LANCZOS)
        picture.save(INPUTS / "avatars" / (variant["slug"] + ".png"))
    for column in features["columns"]:
        shutil.copyfile(assets / "Icons" / (column["icon"] + ".png"), INPUTS / "icons" / (column["icon"] + ".png"))
    for icon in (root / "dist/features/icons").glob("*.png"):
        shutil.copyfile(icon, INPUTS / "menu-icons" / icon.name)
    for font in ("AtkinsonHyperlegible-Regular.ttf", "AtkinsonHyperlegible-Bold.ttf", "OFL.txt"):
        shutil.copyfile(assets.parent.parent / "tools/fonts" / font, INPUTS / "fonts" / font)
    shutil.copyfile(root / "modules/adventure-tools/Documentation~/presence-diagram.png", TEXTURES / "presence-diagram.png")


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    name = "AtkinsonHyperlegible-Bold.ttf" if bold else "AtkinsonHyperlegible-Regular.ttf"
    return ImageFont.truetype(str(INPUTS / "fonts" / name), size)


def fitted(draw: ImageDraw.ImageDraw, text: str, width: float, size: int, bold: bool = False, least: int = 9):
    """The largest font no bigger than `size` in which `text` is at most `width` wide."""
    while size > least and draw.textlength(text, font=font(size, bold)) > width:
        size -= 1
    return font(size, bold)


def wrapped(draw: ImageDraw.ImageDraw, text: str, width: float, height: float, size: int):
    """`text` broken into lines that fit `width`, at the largest size whose lines also fit `height`."""
    while size > 9:
        face = font(size)
        lines, line = [], ""
        for word in text.split():
            trial = (line + " " + word).strip()
            if draw.textlength(trial, font=face) <= width or not line:
                line = trial
            else:
                lines.append(line)
                line = word
        lines.append(line)
        if all(draw.textlength(each, font=face) <= width for each in lines) and len(lines) * size * 1.22 <= height:
            return face, lines
        size -= 1
    return font(9), [text]


def chip(picture: Image.Image, icon_path: pathlib.Path, at: tuple[int, int], size: int) -> None:
    """A menu icon on a violet disc: the icons are white stickers, which a pale board would lose."""
    disc = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(disc).ellipse((0, 0, size - 1, size - 1), fill=PALETTE["violet"])
    picture.alpha_composite(disc, at)
    if icon_path.exists():
        icon = Image.open(icon_path).convert("RGBA").resize((int(size * 0.8), int(size * 0.8)), Image.LANCZOS)
        picture.alpha_composite(icon, (at[0] + int(size * 0.1), at[1] + int(size * 0.1)))


# ---- the feature table ----

def table() -> Image.Image:
    features = json.loads((SPEC / "features.json").read_text(encoding="utf-8"))
    pedestals = json.loads((SPEC / "pedestals.json").read_text(encoding="utf-8"))["pedestals"]
    labels = {pedestal["slug"]: pedestal["label"] for pedestal in pedestals}
    order = [pedestal["slug"] for pedestal in pedestals]
    variants = sorted(features["variants"], key=lambda variant: order.index(variant["slug"]) if variant["slug"] in order else 99)
    columns = features["columns"]

    width, height = 2048, 1024
    picture = Image.new("RGBA", (width, height), PALETTE["ice"])
    draw = ImageDraw.Draw(picture)
    draw.rectangle((0, 0, width - 1, height - 1), outline=PALETTE["ink"], width=10)

    left, top, margin = 430, 300, 24
    column_width = (width - left - margin) / len(columns)
    row_height = (height - top - margin) / len(variants)

    # The key, in the corner the rows' names leave free.
    key = font(26, True)
    draw.text((margin + 6, margin + 4), "every avatar, every feature", font=fitted(draw, "every avatar, every feature", left - 2 * margin, 34, True), fill=PALETTE["ink"])
    draw.ellipse((margin + 10, 90, margin + 34, 114), fill=PALETTE["ink"])
    draw.text((margin + 46, 86), "on every platform it is for", font=fitted(draw, "on every platform it is for", left - 90, 26), fill=PALETTE["ink"])
    draw.ellipse((margin + 10, 132, margin + 34, 156), outline=PALETTE["ink"], width=5)
    draw.text((margin + 46, 128), "on PC alone", font=fitted(draw, "on PC alone", left - 90, 26), fill=PALETTE["ink"])
    del key

    # Columns: the group's name over its icons, each column's own name standing on end.
    group_start = 0
    for index, column in enumerate(columns):
        x = left + index * column_width
        last_of_group = index + 1 == len(columns) or columns[index + 1]["group"] != column["group"]
        chip(picture, INPUTS / "icons" / (column["icon"] + ".png"), (int(x + (column_width - 52) / 2), top - 64), 52)
        name = SHORT.get(column["icon"], column["label"])
        face = fitted(draw, name, 166, 24)
        label = Image.new("RGBA", (170, int(column_width)), (0, 0, 0, 0))
        ImageDraw.Draw(label).text((2, (column_width - face.size) / 2 - 2), name, font=face, fill=PALETTE["ink"])
        label = label.rotate(90, expand=True)
        picture.alpha_composite(label, (int(x), top - 72 - 170))
        if last_of_group:
            x0, x1 = left + group_start * column_width, left + (index + 1) * column_width
            group = column["group"]
            draw.rectangle((x0 + 3, margin, x1 - 3, margin + 30), fill=PALETTE["violet"])
            draw.text(((x0 + x1) / 2, margin + 15), group, font=fitted(draw, group, x1 - x0 - 10, 22, True), fill=PALETTE["ice"], anchor="mm")
            if index + 1 < len(columns):
                draw.line((x1, margin + 34, x1, height - margin), fill=PALETTE["lavender"], width=3)
            group_start = index + 1

    # Rows: the avatar's picture and name, its platforms, and a mark in each column it has.
    for row, variant in enumerate(variants):
        y = top + row * row_height
        if row % 2 == 0:
            draw.rectangle((margin, y, width - margin, y + row_height), fill=PALETTE["panel"])
        avatar = INPUTS / "avatars" / (variant["slug"] + ".png")
        size = int(row_height - 6)
        if avatar.exists():
            face_picture = Image.open(avatar).convert("RGBA").resize((size, size), Image.LANCZOS)
            picture.alpha_composite(face_picture, (margin + 4, int(y + 3)))
        name = labels.get(variant["slug"], variant["slug"])
        platforms = " / ".join({"pc": "PC", "android": "Quest", "ios": "iOS"}[p] for p in variant["platforms"])
        text_left = margin + size + 14
        draw.text((text_left, y + row_height * 0.36), name, font=fitted(draw, name, left - text_left - 128, int(row_height * 0.5), True), fill=PALETTE["ink"], anchor="lm")
        draw.text((left - 10, y + row_height * 0.36), platforms, font=fitted(draw, platforms, 120, int(row_height * 0.34)), fill=PALETTE["violet"], anchor="rm")
        for index, column in enumerate(columns):
            reach = variant["cells"].get(column["icon"])
            if reach is None:
                continue
            cx, cy, r = left + (index + 0.5) * column_width, y + row_height / 2, min(column_width, row_height) * 0.26
            if reach == "all":
                draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=PALETTE["ink"])
            else:
                draw.ellipse((cx - r, cy - r, cx + r, cy + r), outline=PALETTE["ink"], width=5)
    return picture


# ---- the menu boards ----

def find(entries, path):
    for entry in entries:
        if entry["name"] == path[0]:
            return entry if len(path) == 1 else find(entry.get("entries") or [], path[1:])
    return None


def boards() -> Image.Image:
    menus = {menu["slug"]: menu["menu"] for menu in json.loads((SPEC / "menus.json").read_text(encoding="utf-8"))}
    tutorials = json.loads((SPEC / "tutorials.json").read_text(encoding="utf-8"))["boards"]
    pedestals = {p["slug"]: p["label"] for p in json.loads((SPEC / "pedestals.json").read_text(encoding="utf-8"))["pedestals"]}
    if len(tutorials) > BOARD_COLUMNS * BOARD_ROWS:
        sys.exit(f"hall-pictures: {len(tutorials)} boards, and the atlas holds {BOARD_COLUMNS * BOARD_ROWS}")

    size = 2048
    picture = Image.new("RGBA", (size, size), PALETTE["ice"])
    cell_width, cell_height = size / BOARD_COLUMNS, size / BOARD_ROWS
    for index, board in enumerate(tutorials):
        menu = menus.get(board["slug"])
        if menu is None:
            sys.exit(f"hall-pictures: board {index}: no menu for {board['slug']} in Spec/menus.json")
        steps, entries = [], menu
        for depth in range(len(board["path"])):
            step = find(entries, board["path"][depth:depth + 1])
            if step is None:
                sys.exit(f"hall-pictures: board {index}: {board['slug']} has no menu entry {' > '.join(board['path'][:depth + 1])}")
            steps.append(step)
            entries = step.get("entries") or []
        if not entries:
            sys.exit(f"hall-pictures: board {index}: {' > '.join(board['path'])} on {board['slug']} is not a submenu")

        column, row = index % BOARD_COLUMNS, index // BOARD_COLUMNS
        x0, y0 = int(column * cell_width), int(row * cell_height)
        x1, y1 = int((column + 1) * cell_width), int((row + 1) * cell_height)
        cell = Image.new("RGBA", (x1 - x0, y1 - y0), PALETTE["ice"])
        draw = ImageDraw.Draw(cell)
        w, h = cell.size
        draw.rectangle((4, 4, w - 5, h - 5), outline=PALETTE["ink"], width=6)
        pad = 18

        # Where it is: the path through the menu, each step with its own icon.
        y = pad
        crumb_size = 34
        trail = "  >  ".join(step["name"] for step in steps)
        chip(cell, INPUTS / "menu-icons" / (steps[-1]["icon"] + ".png"), (pad, y), 52)
        draw.text((pad + 64, y + 14), trail, font=fitted(draw, trail, w - pad * 2 - 64, crumb_size, True), fill=PALETTE["ink"], anchor="lm")
        owner = "on " + pedestals.get(board["slug"], board["slug"])
        draw.text((pad + 64, y + 42), owner, font=fitted(draw, owner, w - pad * 2 - 64, 20), fill=PALETTE["violet"], anchor="lm")
        y += 66
        draw.line((pad, y, w - pad, y), fill=PALETTE["lavender"], width=3)
        y += 10

        # What is in it.
        note_height = 92
        room = h - y - note_height - pad
        line = min(44, room / max(1, len(entries)))
        for entry in entries:
            chip(cell, INPUTS / "menu-icons" / (entry["icon"] + ".png"), (pad, int(y + 2)), int(line - 6))
            kind = KINDS.get(entry["type"], entry["type"].lower())
            kind_face = font(int(line * 0.42))
            kind_width = draw.textlength(kind, font=kind_face) + 16
            draw.rounded_rectangle((w - pad - kind_width, y + line * 0.2, w - pad, y + line * 0.8), radius=8, fill=PALETTE["lavender"])
            draw.text((w - pad - kind_width / 2, y + line / 2), kind, font=kind_face, fill=PALETTE["ink"], anchor="mm")
            name_left = pad + line + 4
            draw.text((name_left, y + line / 2), entry["name"], font=fitted(draw, entry["name"], w - pad - kind_width - 10 - name_left, int(line * 0.56)), fill=PALETTE["ink"], anchor="lm")
            y += line

        # What it does that the menu does not say.
        top = h - pad - note_height
        draw.rectangle((pad, top, w - pad, h - pad), fill=PALETTE["banana"], outline=PALETTE["ink"], width=3)
        face, lines = wrapped(draw, board["note"], w - pad * 2 - 20, note_height - 14, 22)
        for number, text in enumerate(lines):
            draw.text((pad + 10, top + 7 + number * face.size * 1.22), text, font=face, fill=PALETTE["ink"])
        picture.alpha_composite(cell, (x0, y0))
    return picture


def plaque() -> Image.Image:
    """The plaque on the bunny's plinth: whose bunny it is, as its repository asks."""
    picture = Image.new("RGBA", (1024, 256), PALETTE["ice"])
    draw = ImageDraw.Draw(picture)
    draw.rectangle((0, 0, 1023, 255), outline=PALETTE["ink"], width=10)
    title = "the Stanford bunny"
    credit = "Stanford Computer Graphics Laboratory, Stanford 3D Scanning Repository"
    draw.text((512, 92), title, font=fitted(draw, title, 960, 84, True), fill=PALETTE["ink"], anchor="mm")
    draw.text((512, 188), credit, font=fitted(draw, credit, 960, 40), fill=PALETTE["violet"], anchor="mm")
    return picture


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--take", type=pathlib.Path, help="a cass-avatar checkout to copy the inputs from first")
    arguments = parser.parse_args()
    if arguments.take:
        take(arguments.take.resolve())

    table().convert("RGB").save(TEXTURES / "feature-table.png", optimize=True)
    boards().convert("RGB").save(TEXTURES / "menu-boards.png", optimize=True)
    plaque().convert("RGB").save(TEXTURES / "credit-bunny.png", optimize=True)
    (SPEC / "hall-pictures.txt").write_text(stamp() + "\n", encoding="utf-8", newline="\n")
    print("hall-pictures: Textures/feature-table.png, Textures/menu-boards.png, Textures/credit-bunny.png, Spec/hall-pictures.txt")
    return 0


if __name__ == "__main__":
    sys.exit(main())
