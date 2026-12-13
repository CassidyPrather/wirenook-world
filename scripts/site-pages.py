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

    python scripts/site-pages.py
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
        "words": [{"en": en, "jbo": jbo} for en, jbo in known.get("words", {}).items()],
        "posts": [titles.get(post["path"].strip("/").split("/")[-1]) or quoted(post["title"]) for post in posts],
        "reviews": [quoted(review["title"]) for review in reviews],
    }
    LOJBAN.write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")


def copy_pictures(site):
    from PIL import Image

    folder = ROOT / "Packages/net.wirenook.world/Textures/site"
    folder.mkdir(parents=True, exist_ok=True)
    for name, (source, limit, pixels) in PICTURES.items():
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


def main():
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
            })
        else:
            posts.append({
                "path": "/blog/" + slug_of(path, matter) + "/",
                "title": title,
                "date": date,
                "section": section,
                "reflection": '"reflection"' in tags,
                "theme": field(matter, "theme") or "",
            })
            head = newsprint(path)
            if head:
                posts[-1]["newsprint"] = head

    copy_pictures(site)
    posts.sort(key=lambda p: (p["date"], p["path"]))
    reviews.sort(key=lambda r: (r["date"], r["path"]))
    out = {"pages": pages, "posts": posts, "reviews": reviews}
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
