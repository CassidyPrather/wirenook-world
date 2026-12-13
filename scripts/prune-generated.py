#!/usr/bin/env python3
"""Deletes the meshes and materials the world builder made that nothing uses any more.

WorldKit writes a file for each mesh and material it makes, and never knows which of an older
build's it no longer asks for. Run this after `scripts/world.sh rebuild`, before a commit. It
reads the scene, and every asset and prefab in the package, for the files they name.

    python scripts/prune-generated.py          # say what is unused
    python scripts/prune-generated.py --delete # and delete it
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
PACKAGE = ROOT / "Packages/net.wirenook.world"
GUID = re.compile(rb"guid: ([0-9a-f]{32})")


def main() -> None:
    made = {}
    for folder in ("Meshes", "Materials"):
        for meta in (PACKAGE / folder).rglob("*.meta"):
            asset = meta.with_suffix("")
            if asset.is_file():
                made[GUID.search(meta.read_bytes()).group(1)] = asset
    users = [ROOT / "Assets/Scenes/Wirenook.unity"]
    for pattern in ("*.asset", "*.prefab", "*.mat", "*.unity"):
        users += [path for path in PACKAGE.rglob(pattern) if path.parent.name != "Meshes"]
    used = {guid for path in users for guid in GUID.findall(path.read_bytes())}
    unused = sorted(path for guid, path in made.items() if guid not in used)
    for path in unused:
        print(path.relative_to(ROOT).as_posix())
        if "--delete" in sys.argv[1:]:
            path.unlink()
            path.with_name(path.name + ".meta").unlink()
    print(f"{len(made)} made, {len(unused)} unused{', deleted' if '--delete' in sys.argv[1:] else ''}")


if __name__ == "__main__":
    main()
