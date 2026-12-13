#!/usr/bin/env python3
"""The website's pages, as the world needs them: Spec/site.json.

Every area of the world is a page of wirenook.net. This reads the site's
source (CASS_WEBSITE, default ../../../cass-website from this repository,
which is where it sits beside cass-avatar) and writes, for the generator:

  pages     the site's top-level pages: path, title, layout and theme
  posts     the blog's posts that are not reviews: path, title, date, section, theme,
            and for a post printed as a broadsheet, the furniture of its front page
  reviews   every review: path, title, date, site, verdict

It writes Spec/jbo.json too, from the site's data/translations/jbo.toml: the pages' paths, the
posts' titles and the world's other words in lojban, for while the world's translation is cut off.
What the site has no translation of is quoted whole.

Only titles, dates and addresses are copied, and a broadsheet's nameplate and
headline: the world shows names, and the words of a page stay on the page. The file is committed, so the world builds
without the website beside it; run this again when the site gains a page.

    python scripts/site-pages.py [--mode mild|wet|dry]

The mode is what the world has on its shelves, after the site's own switch:

  mild  everything but the posts labelled `angst` in their front matter (the default: a place
        people drop in on is not the place for those)
  wet   everything, as on the site
  dry   only the posts that say `dry: true`

What is left out is left out here, so it is nowhere in the world at all, and the shelves close
up round it. A post's `author:` and `labels:` are carried along for the world to use.
Run scripts/site-atlas.py after it, and rebuild.
"""
import json
import os
import re
import sys
import tomllib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SPEC = ROOT / "Packages/net.wirenook.world/Spec/site.json"
LOJBAN = ROOT / "Packages/net.wirenook.world/Spec/jbo.json"

# The labels that keep a post out of the world in mild mode.
KEPT_OUT = {"angst"}


def front_matter(path):
    text = path.read_text(encoding="utf-8")
    match = re.match(r"---\r?\n(.*?)\r?\n---", text, re.S)
    return match.group(1) if match else ""


def field(matter, name):
    match = re.search(r"^" + re.escape(name) + r":\s*(.*?)\s*$", matter, re.M)
    if not match:
        return None
    value = match.group(1)
    if len(value) >= 2 and value[0] == value[-1] and value[0] in "\"'":
        value = value[1:-1]
    return value


def nested(matter, block, name):
    match = re.search(r"^" + re.escape(block) + r":\s*\n((?:[ \t]+.*\n?)*)", matter, re.M)
    if not match:
        return None
    return field(re.sub(r"^[ \t]+", "", match.group(1), flags=re.M), name)


def newsprint(path):
    """The newsprint-head shortcode's fields (paper, motto, headline, deck, ...), if the post has one."""
    text = path.read_text(encoding="utf-8")
    match = re.search(r"\{\{<\s*newsprint-head(.*?)>\}\}", text, re.S)
    if not match:
        return None
    return {key: value for key, value in re.findall(r'(\w+)="([^"]*)"', match.group(1))}


def slug_of(path, matter):
    return field(matter, "slug") or path.stem


# The site's own art that the world shows, all of it from static/images/wirenook/, which the
# site licenses AGPL-3.0-or-later like this repository (its data/image_licenses.toml). Each is
# written no larger than its limit; pixel art keeps its pixels. Nothing from no-relicensing/ or
# OPL/ is copied: those are other people's.
PICTURES = {
    "logo": ("logo/wirenook-tri-center.png", 512, False),
    "poly-bunyn-dithered": ("poly-bunyn-dithered.png", 1337, True),
    "grill-dithered": ("wirenook-grill.png", 1209, True),
    "grid-cone": ("grid-cone.png", 1024, False),
    "grid-square": ("grid-square.png", 900, False),
    # The games' screenshots are added to these from the site's list of games.
    "volumetric-clouds": ("volumetric-clouds.png", 1024, False),
}


def quoted(name):
    """How lojban quotes a name that is not lojban: "the thing named, in English, ..."."""
    return f"la'o gy. {name} .gy"


def lojban(site, posts, reviews):
    """Writes Spec/jbo.json: pairs for the generator (JsonUtility reads no dictionaries), and a title for each post and review, in the spec's order."""
    with open(site / "data/translations/jbo.toml", "rb") as handle:
        known = tomllib.load(handle)
    titles = known.get("posts", {})
    out = {
        "paths": [{"en": en, "jbo": jbo} for en, jbo in known.get("paths", {}).items()],
        "words": [{"en": en, "jbo": jbo} for en, jbo in {
            **{game["title"]: titles.get(game["path"]) or quoted(game["title"]) for game in games(site)},
            **known.get("words", {}),
        }.items()],
        "posts": [titles.get(post["path"].strip("/").split("/")[-1]) or quoted(post["title"]) for post in posts],
        "reviews": [quoted(review["title"]) for review in reviews],
    }
    LOJBAN.write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")


def games(site):
    """The games the site lists, in its order. What is inside an HTML comment there is delisted, and stays so here."""
    text = (site / "content/games.md").read_text(encoding="utf-8")
    text = text.split("\n---", 1)[1]  # past the front matter, which explains itself with examples
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    found = re.findall(r'\{\{<\s*game\s+"([^"]+)"\s+"([^"]+)"\s*>\}\}(.*?)\{\{<\s*/game', text, re.S)
    return [{"path": slug, "title": title, "caption": re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", caption).strip()} for slug, title, caption in found]


def brief(site):
    """The designer's brief at the top of the press kit, quoted there verbatim: its points, and whose it is."""
    matter = front_matter(site / "content/style.md")
    points = re.search(r"^brief: \|\s*\n((?:[ \t]+.*\n?)*)", matter, re.M).group(1)
    return {"points": [line.strip()[2:] for line in points.splitlines() if line.strip()], "by": field(matter, "brief_by")}


def palettes(site):
    """The colours the press kit samples from the art, a row for each thing they are from."""
    kit = tomllib.loads((site / "data/press_kit.toml").read_text(encoding="utf-8"))
    return [{"title": row["alt"], "colors": row["colors"]} for row in kit["palette"]]


def copy_pictures(site):
    from PIL import Image

    folder = ROOT / "Packages/net.wirenook.world/Textures/site"
    folder.mkdir(parents=True, exist_ok=True)
    screens = {"game-" + game["path"]: (f"blog/reflections/{game['path']}.png", 512, False) for game in games(site)}
    for name, (source, limit, pixels) in {**PICTURES, **screens}.items():
        image = Image.open(site / "static/images/wirenook" / source).convert("RGBA")
        if max(image.size) > limit:
            scale = limit / max(image.size)
            size = (round(image.width * scale), round(image.height * scale))
            image = image.resize(size, Image.NEAREST if pixels else Image.LANCZOS)
        target = folder / (name + ".png")
        before = target.read_bytes() if target.exists() else None
        image.save(target, optimize=True)
        if before is not None and before != target.read_bytes():
            # Saved afresh from the same pixels can differ only in how it was packed; keep the old.
            if list(Image.open(target).getdata()) == list(Image.open(__import__("io").BytesIO(before)).getdata()):
                target.write_bytes(before)


def shown(entry, mode):
    """Whether a post is one for that mode."""
    return mode == "wet" or (entry["dry"] if mode == "dry" else not KEPT_OUT.intersection(entry["labels"]))


def main():
    mode = sys.argv[sys.argv.index("--mode") + 1] if "--mode" in sys.argv else "mild"
    if mode not in ("wet", "mild", "dry"):
        print(f"site-pages: no mode {mode}; it is mild, wet or dry", file=sys.stderr)
        return 2
    site = Path(os.environ.get("CASS_WEBSITE", ROOT.parent.parent.parent / "cass-website")).resolve()
    content = site / "content"
    if not content.is_dir():
        print(f"site-pages: no site at {site} (set CASS_WEBSITE)", file=sys.stderr)
        return 2

    pages = []
    for path in sorted(content.glob("*.md")):
        if path.name == "_index.md":
            continue
        matter = front_matter(path)
        pages.append({
            "path": "/" + path.stem + "/",
            "title": field(matter, "title") or path.stem,
            "layout": field(matter, "layout") or "",
            "theme": field(matter, "theme") or "",
        })

    posts, reviews = [], []
    blog = content / "blog"
    for path in sorted(blog.rglob("*.md")):
        if path.name == "_index.md":
            continue
        matter = front_matter(path)
        if (field(matter, "draft") or "").lower() == "true":
            continue
        relative = path.relative_to(blog)
        section = relative.parts[0] if len(relative.parts) > 1 else ""
        date = (field(matter, "date") or "")[:10]
        title = field(matter, "title") or path.stem
        tags = field(matter, "tags") or ""
        about = {
            "dry": (field(matter, "dry") or "").lower() == "true",
            "labels": re.findall(r"[\w-]+", field(matter, "labels") or ""),
            "author": field(matter, "author") or "",
        }
        if section == "reviews" or '"review"' in tags or "'review'" in tags:
            site_name = nested(matter, "review", "site") or (relative.parts[1] if section == "reviews" else "blog")
            verdict = nested(matter, "review", "recommended")
            rating = nested(matter, "review", "rating")
            reviews.append({
                "path": "/blog/" + slug_of(path, matter) + "/",
                "title": title,
                "date": date,
                "site": site_name,
                "recommended": verdict,
                "rating": rating,
                **about,
            })
        else:
            posts.append({
                "path": "/blog/" + slug_of(path, matter) + "/",
                "title": title,
                "date": date,
                "section": section,
                "reflection": '"reflection"' in tags,
                "theme": field(matter, "theme") or "",
                **about,
            })
            head = newsprint(path)
            if head:
                posts[-1]["newsprint"] = head

    posts, reviews = [p for p in posts if shown(p, mode)], [r for r in reviews if shown(r, mode)]
    copy_pictures(site)
    posts.sort(key=lambda p: (p["date"], p["path"]))
    reviews.sort(key=lambda r: (r["date"], r["path"]))
    out = {"mode": mode, "pages": pages, "posts": posts, "reviews": reviews, "games": games(site), "brief": brief(site), "palettes": palettes(site)}
    text = json.dumps(out, ensure_ascii=False, indent=1) + "\n"
    SPEC.write_text(text, encoding="utf-8", newline="\n")
    lojban(site, posts, reviews)
    years = {}
    for review in reviews:
        years[review["date"][:4]] = years.get(review["date"][:4], 0) + 1
    sys.stdout.buffer.write(f"site-pages: {len(pages)} pages, {len(posts)} posts, {len(reviews)} reviews {sorted(years.items())}\n".encode("utf-8"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
