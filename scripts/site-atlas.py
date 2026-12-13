#!/usr/bin/env python3
"""Letter the cards of the blog and the review hall into two pictures, one draw each.

    python scripts/site-atlas.py

Reads Packages/net.wirenook.world/Spec/site.json (scripts/site-pages.py writes it) and writes:

- Textures/site/reviews.png: a card for every review, in the spec's order, then a numeral for
  every year the reviews span; Textures/site/posts.png: a card for every post, in the spec's order.
  Beside each, the same in lojban (-jbo), from Spec/jbo.json.
- Spec/site-atlas.json: the grid of each picture, so the generator finds a card by its place in
  the spec (cell i is column i % columns, row i // columns, counted from the top).

The words on the cards are the site's own: the title of each review and post, and its date. The
lettering is Atkinson Hyperlegible (SIL OFL 1.1, Textures~/hall/fonts), used here and not shipped.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Packages", "net.wirenook.world")
FONTS = os.path.join(ROOT, "Textures~", "hall", "fonts")


def palette():
    colours = {}
    with open(os.path.join(ROOT, "Spec", "wirenook-palette.toml"), encoding="utf-8") as f:
        for line in f:
            for part in line.split("],"):
                if '["' in part and '"#' in part:
                    name = part.split('["', 1)[1].split('"', 1)[0]
                    hexa = part.split('"#', 1)[1][:6]
                    colours[name] = tuple(int(hexa[i:i + 2], 16) for i in (0, 2, 4))
    return colours


P = palette()


def font(bold, size):
    name = "AtkinsonHyperlegible-Bold.ttf" if bold else "AtkinsonHyperlegible-Regular.ttf"
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def wrap(draw, text, face, width, lines):
    """The text in at most that many lines no wider than width, the last cut with an ellipsis."""
    words = text.split()
    out, line = [], ""
    for word in words:
        trial = (line + " " + word).strip()
        if draw.textlength(trial, font=face) <= width:
            line = trial
            continue
        if line:
            out.append(line)
        line = word
        if len(out) == lines:
            break
    if line and len(out) < lines:
        out.append(line)
    if len(out) == lines and " ".join(out) != " ".join(words):
        last = out[-1]
        while last and draw.textlength(last + "…", font=face) > width:
            last = last[:-1]
        out[-1] = last.rstrip() + "…"
    # A single word wider than the card is cut too.
    for i, l in enumerate(out):
        while draw.textlength(l, font=face) > width and len(l) > 1:
            l = l[:-2] + "…"
        out[i] = l
    return out


def card(draw, x, y, w, h, title, date, mark, sizes, edge="violet"):
    border = max(3, h // 24)
    draw.rectangle([x, y, x + w - 1, y + h - 1], fill=P[edge])
    draw.rectangle([x + border, y + border, x + w - 1 - border, y + h - 1 - border], fill=P["panel-strong"])
    # The site's dotted panel, faintly.
    for dy in range(y + border + 6, y + h - border - 3, 12):
        for dx in range(x + border + 6, x + w - border - 3, 12):
            draw.rectangle([dx, dy, dx + 1, dy + 1], fill=P["pink"])
    pad = border + h // 12
    title_size, date_size, lines = sizes
    face = font(True, title_size)
    small = font(False, date_size)
    text_width = w - 2 * pad - (h // 4 if mark else 0)
    rows = wrap(draw, title, face, text_width, lines)
    ty = y + pad
    for row in rows:
        draw.text((x + pad, ty), row, font=face, fill=P["ink"])
        ty += int(title_size * 1.15)
    draw.text((x + pad, y + h - pad - date_size), date, font=small, fill=P["indigo"])
    if mark:
        r = h // 10
        cx, cy = x + w - pad - r, y + pad + r
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=P[mark], outline=P["ink"], width=2)


def numeral(draw, x, y, w, h, year):
    face = font(True, int(h * 0.78))
    width = draw.textlength(year, font=face)
    draw.text((x + (w - width) / 2, y + h * 0.06), year, font=face, fill=P["white"])


# Each review's card is edged in a colour for the site it was first written on, as the site
# themes each review by where it came from.
EDGES = {"steam": "night-4", "goodreads": "wood", "vndb": "harbour", "blog": "violet"}


def reviews_picture(reviews, titles, path):
    """Reviews: 256 x 112 cells, 16 across; the years after them."""
    years = sorted({r["date"][:4] for r in reviews})
    cw, ch, cols = 256, 112, 16
    count = len(reviews) + len(years)
    rows = (count + cols - 1) // cols
    height = 1
    while height < rows * ch:
        height *= 2
    picture = Image.new("RGB", (cols * cw, height), P["ink"])
    draw = ImageDraw.Draw(picture)
    for i, r in enumerate(reviews):
        x, y = (i % cols) * cw, (i // cols) * ch
        rec = r.get("recommended")
        mark = "mint" if rec in (True, "true") else "pink" if rec in (False, "false") else None
        card(draw, x, y, cw, ch, titles[i], r["date"], mark, (20, 14, 3), EDGES.get(r.get("site"), "violet"))
    for j, year in enumerate(years):
        i = len(reviews) + j
        numeral(draw, (i % cols) * cw, (i // cols) * ch, cw, ch, year)
    picture.save(path, optimize=True)
    return {"columns": cols, "cellWidth": cw, "cellHeight": ch, "width": picture.width,
            "height": picture.height, "count": len(reviews), "years": years}


def posts_picture(posts, titles, path):
    """Posts: 512 x 160 cells, 4 across."""
    cw, ch, cols = 512, 160, 4
    rows = (len(posts) + cols - 1) // cols
    height = 1
    while height < rows * ch:
        height *= 2
    picture = Image.new("RGB", (cols * cw, height), P["ink"])
    draw = ImageDraw.Draw(picture)
    for i, p in enumerate(posts):
        mark = {"cohost": "magenta", "reflections": "lavender"}.get(p.get("section"), "cyan")
        card(draw, (i % cols) * cw, (i // cols) * ch, cw, ch, titles[i], p["date"], mark, (34, 22, 2))
    picture.save(path, optimize=True)
    return {"columns": cols, "cellWidth": cw, "cellHeight": ch, "width": picture.width,
            "height": picture.height, "count": len(posts), "years": []}


def main():
    with open(os.path.join(ROOT, "Spec", "site.json"), encoding="utf-8") as f:
        site = json.load(f)
    with open(os.path.join(ROOT, "Spec", "jbo.json"), encoding="utf-8") as f:
        jbo = json.load(f)
    out = os.path.join(ROOT, "Textures", "site")
    os.makedirs(out, exist_ok=True)
    reviews, posts = site["reviews"], site["posts"]
    grids = {
        "reviews": reviews_picture(reviews, [r["title"] for r in reviews], os.path.join(out, "reviews.png")),
        "posts": posts_picture(posts, [p["title"] for p in posts], os.path.join(out, "posts.png")),
    }
    # The same cards in lojban, cell for cell, for while the world's translation is cut off.
    reviews_picture(reviews, jbo["reviews"], os.path.join(out, "reviews-jbo.png"))
    posts_picture(posts, jbo["posts"], os.path.join(out, "posts-jbo.png"))
    years = grids["reviews"]["years"]

    with open(os.path.join(ROOT, "Spec", "site-atlas.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(grids, f, indent=2)
        f.write("\n")
    sys.stdout.buffer.write(f"site-atlas: {len(reviews)} reviews and {len(years)} years, {len(posts)} posts\n".encode())


if __name__ == "__main__":
    main()
