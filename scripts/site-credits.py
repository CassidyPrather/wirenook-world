#!/usr/bin/env python3
"""Who made what the packages and the avatars are made of: Spec/credits.json.

The Licenses room has a board for the world, one for wirenook.net's packages
and one for its avatars. The world's is read from this repository's own
CREDITS.md as it is built. The others are in repositories that are beside this
one only on a machine that has all of them (cass-avatar and its modules), so
this copies what the boards say, and the file is committed.

    python scripts/site-credits.py

CASS_AVATAR is where they are (default: two up from this repository). A credit
is a line, "Author: licence", once each, in the order the files have them.
"""
import json
import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SPEC = ROOT / "Packages/net.wirenook.world/Spec/credits.json"


def clean(text):
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", text)
    text = text.replace("**", "").replace("`", "")
    return re.sub(r"\s*\([^)]*\)", "", text).strip()


def credits(path):
    """The same reading as WorldBuild.Credits: the last two cells of each row of the tables."""
    out = []
    if not path.is_file():
        return out
    for line in path.read_text(encoding="utf-8").splitlines():
        if not line.startswith("| ") or line.startswith(("| Asset", "| ---")):
            continue
        cells = line.strip().strip("|").split(" | ")
        if len(cells) < 4:
            continue
        authors, licences = cells[-2].split(";"), cells[-1].split(";")
        pairs = zip(authors, licences) if len(authors) == len(licences) else [(cells[-2], cells[-1])]
        for author, licence in pairs:
            who, terms = clean(author), clean(licence).removeprefix("font ")
            # The rabbit and the rest of the site's commissioned art, in the files' own long words.
            commissioned = re.search(r"the site credits (.+?) for commissioned artwork", who)
            if commissioned:
                who = commissioned.group(1) + (" (Pixel20012)" if "Pixel20012" in author else "")
                terms = "commissioned artwork, AGPLv3"
            # A board has room for the name of the terms, not for the terms.
            line = f"{who}: {re.split(r'[;.] ', terms)[0]}".rstrip(".")
            if who != "Cassidy Prather" and line not in out:
                out.append(line)
    return out


def main():
    home = Path(os.environ.get("CASS_AVATAR", ROOT.parent.parent)).resolve()
    if not (home / "modules").is_dir():
        print(f"site-credits: no cass-avatar at {home} (set CASS_AVATAR)", file=sys.stderr)
        return 2
    packages = []
    for module in sorted((home / "modules").iterdir()):
        if module.name == ROOT.name:
            continue
        for line in credits(module / "CREDITS.md"):
            if line not in packages:
                packages.append(line)
    # The artist the whole look comes from goes first, whatever order the files have.
    packages.sort(key=lambda line: "commissioned artwork" not in line)
    out = {"packages": packages, "avatars": sorted(credits(home / "CREDITS.md"), key=lambda line: "commissioned artwork" not in line)}
    SPEC.write_text(json.dumps(out, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print(f"site-credits: {len(out['packages'])} for the packages, {len(out['avatars'])} for the avatars")
    return 0


if __name__ == "__main__":
    sys.exit(main())
