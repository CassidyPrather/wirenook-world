#!/usr/bin/env python3
"""Low-poly props from the local CC0 mirror, made over into the world's own kind of prop.

    scripts/import-props.py            (needs the mirror at http://cc0.cor.home and Pillow)

Each prop below is fetched as OBJ (with its MTL and the texture the MTL names) into dist/cc0/,
which git ignores, and written to Packages/net.wirenook.world/Meshes~/cc0-<name>.obj as faces
only: every face given one colour of the wirenook.net palette (`usemtl <palette name>`), the one
nearest the colour it had (its material's diffuse colour times its texture at the face's middle),
the model stood on y = 0 and centred over the origin, at its own size. WorldProps reads those
files into props drawn by the one prop material, so an imported thing costs no texture and no
material of its own. CREDITS.md names each pack.

The downloaded files are data, not code: they are read, never run.
"""
import json
import pathlib
import re
import sys
import urllib.parse
import urllib.request

from PIL import Image

WORLD = pathlib.Path(__file__).resolve().parent.parent
PACKAGE = WORLD / "Packages/net.wirenook.world"
OUT = PACKAGE / "Meshes~"
CACHE = WORLD / "dist/cc0"
MIRROR = "http://cc0.cor.home"

# name: (mirror item id, OBJ path in the mirror[, recolouring]). The id is for CREDITS.md and for finding
# it again. A recolouring maps the palette colour a face came out as to the one it should be, where the
# nearest colour loses what the thing is about (a raw patty and a cooked one both come out brown).
PROPS = {
    "torch": ("kaykit-dungeon-pack/torch", "packs/kaykit-dungeon-pack/KayKit_Dungeon_Pack_1.1_FREE/Assets/obj/torch.obj"),
    "popsicle": ("kenney-food-kit/popsicle", "packs/kenney-food-kit/Models/OBJ format/popsicle.obj", {"brass": "cyan"}),
    "wrench": ("rpg-tools-bits/wrench_A", "packs/rpg-tools-bits/KayKit_RPGToolsBits_1.0_FREE/Assets/obj/wrench_A.obj"),
    "mallet": ("rpg-tools-bits/mallet", "packs/rpg-tools-bits/KayKit_RPGToolsBits_1.0_FREE/Assets/obj/mallet.obj"),
    "workbench": ("kenney-survival-kit/workbench", "packs/kenney-survival-kit/Models/OBJ format/workbench.obj"),
    "anvil": ("rpg-tools-bits/anvil", "packs/rpg-tools-bits/KayKit_RPGToolsBits_1.0_FREE/Assets/obj/anvil.obj"),
    "well": ("quaternius-lowpoly-medieval-village-pack/props/Well", "packs/quaternius-lowpoly-medieval-village-pack/Medieval Village Pack - Dec 2020/Props/OBJ/Well.obj"),
    "cart": ("kenney-fantasy-town-kit/cart", "packs/kenney-fantasy-town-kit/Models/OBJ format/cart.obj"),
    "patty-raw": ("quaternius-low-poly-food-pack/BurgerPatty_Raw", "packs/quaternius-low-poly-food-pack/Ultimate Food Pack - Oct 2019/OBJ/BurgerPatty_Raw.obj", {"wood-dark": "pink"}),
    "patty-cooked": ("quaternius-low-poly-food-pack/BurgerPatty_Cooked", "packs/quaternius-low-poly-food-pack/Ultimate Food Pack - Oct 2019/OBJ/BurgerPatty_Cooked.obj", {"wood-dark": "wood"}),
    "patty-burnt": ("quaternius-low-poly-food-pack/BurgerPatty_Burned", "packs/quaternius-low-poly-food-pack/Ultimate Food Pack - Oct 2019/OBJ/BurgerPatty_Burned.obj", {"night-4": "soot"}),
    "gazebo": ("quaternius-lowpoly-medieval-village-pack/props/Gazebo", "packs/quaternius-lowpoly-medieval-village-pack/Medieval Village Pack - Dec 2020/Props/OBJ/Gazebo.obj"),
    "hedge": ("kenney-fantasy-town-kit/hedge", "packs/kenney-fantasy-town-kit/Models/OBJ format/hedge.obj"),
    "pot": ("kenney-nature-kit/pot_large", "packs/kenney-nature-kit/Models/OBJ format/pot_large.obj"),
    "flower-purple": ("kenney-nature-kit/flower_purpleA", "packs/kenney-nature-kit/Models/OBJ format/flower_purpleA.obj"),
    "flower-red": ("kenney-nature-kit/flower_redA", "packs/kenney-nature-kit/Models/OBJ format/flower_redA.obj"),
    "log-stack": ("kenney-nature-kit/log_stack", "packs/kenney-nature-kit/Models/OBJ format/log_stack.obj"),
    "stump": ("kenney-nature-kit/stump_round", "packs/kenney-nature-kit/Models/OBJ format/stump_round.obj"),
    "bucket": ("kenney-survival-kit/bucket", "packs/kenney-survival-kit/Models/OBJ format/bucket.obj"),
    "tent": ("kenney-nature-kit/tent_detailedOpen", "packs/kenney-nature-kit/Models/OBJ format/tent_detailedOpen.obj"),
}


def palette() -> dict[str, tuple[int, int, int]]:
    """The palette, read from WorldArt.cs so there is one list of it. Glows are left out: an imported prop does not shine."""
    source = (PACKAGE / "Editor/WorldArt.cs").read_text(encoding="utf-8")
    colours = {}
    for name, hex_ in re.findall(r'\{\s*"([a-z0-9-]+)",\s*"#([0-9a-fA-F]{6})"\s*\}', source):
        if name.startswith("glow-"):
            continue
        colours[name] = tuple(int(hex_[i:i + 2], 16) for i in (0, 2, 4))
    return colours


def nearest(colour, colours) -> str:
    # Redder differences matter less to the eye than green ones; a cheap weighting that does.
    r, g, b = colour
    def distance(other):
        dr, dg, db = r - other[0], g - other[1], b - other[2]
        mean = (r + other[0]) / 2
        return (2 + mean / 256) * dr * dr + 4 * dg * dg + (2 + (255 - mean) / 256) * db * db
    return min(colours, key=lambda name: distance(colours[name]))


def fetch(path: str) -> pathlib.Path:
    local = CACHE / path
    if not local.exists():
        local.parent.mkdir(parents=True, exist_ok=True)
        url = MIRROR + "/" + "/".join(urllib.parse.quote(part) for part in path.split("/"))
        with urllib.request.urlopen(url, timeout=60) as response:
            local.write_bytes(response.read())
    return local


def materials(obj_path: str, obj_text: str):
    """Each material's diffuse colour (0..1) and texture, from the MTL the OBJ names."""
    found = {}
    folder = obj_path.rsplit("/", 1)[0]
    for library in re.findall(r"^mtllib\s+(.+)$", obj_text, re.M):
        text = fetch(folder + "/" + library.strip()).read_text(encoding="utf-8", errors="replace")
        current = None
        for line in text.splitlines():
            parts = line.strip().split(None, 1)
            if not parts:
                continue
            if parts[0] == "newmtl":
                current = parts[1].strip()
                found[current] = {"kd": (1.0, 1.0, 1.0), "map": None}
            elif current and parts[0] == "Kd":
                found[current]["kd"] = tuple(float(v) for v in parts[1].split()[:3])
            elif current and parts[0] == "map_Kd":
                texture = parts[1].strip().split()[-1].replace("\\", "/")
                try:
                    found[current]["map"] = Image.open(fetch(folder + "/" + texture)).convert("RGB")
                except Exception:  # noqa: BLE001  a texture the mirror lacks: the diffuse colour alone
                    found[current]["map"] = None
    return found


def convert(name: str, item: str, path: str, colours, recolour=None) -> str:
    text = fetch(path).read_text(encoding="utf-8", errors="replace")
    mats = materials(path, text)
    positions, uvs, faces = [], [], []
    material = None
    for line in text.splitlines():
        parts = line.split()
        if not parts:
            continue
        if parts[0] == "v":
            positions.append(tuple(float(v) for v in parts[1:4]))
        elif parts[0] == "vt":
            uvs.append(tuple(float(v) for v in parts[1:3]))
        elif parts[0] == "usemtl":
            material = parts[1] if len(parts) > 1 else None
        elif parts[0] == "f":
            corners = []
            for corner in parts[1:]:
                bits = corner.split("/")
                v = int(bits[0])
                t = int(bits[1]) if len(bits) > 1 and bits[1] else None
                corners.append((v - 1 if v > 0 else len(positions) + v, None if t is None else (t - 1 if t > 0 else len(uvs) + t)))
            faces.append((material, corners))

    xs = [p[0] for p in positions]; ys = [p[1] for p in positions]; zs = [p[2] for p in positions]
    centre = ((min(xs) + max(xs)) / 2, min(ys), (min(zs) + max(zs)) / 2)

    out = [f"# {name}: {item} from the CC0 mirror, by scripts/import-props.py. Faces coloured from the wirenook.net palette.",
           f"# size {max(xs) - min(xs):.4f} {max(ys) - min(ys):.4f} {max(zs) - min(zs):.4f}"]
    index = 0
    used = {}
    last = None
    triangles = 0
    for material_name, corners in faces:
        spec = mats.get(material_name, {"kd": (0.8, 0.8, 0.8), "map": None})
        # An MTL's Kd is linear (Blender writes it so); the palette and the textures are sRGB.
        colour = [255 * (c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055) for c in spec["kd"]]
        if spec["map"] is not None and all(t is not None and t < len(uvs) for _, t in corners):
            u = sum(uvs[t][0] for _, t in corners) / len(corners)
            v = sum(uvs[t][1] for _, t in corners) / len(corners)
            w, h = spec["map"].size
            sample = spec["map"].getpixel((min(w - 1, max(0, int((u % 1.0) * w))), min(h - 1, max(0, int((1 - v % 1.0) * h)))))
            colour = [colour[i] * sample[i] / 255 for i in range(3)]
        named = nearest(colour, colours)
        named = (recolour or {}).get(named, named)
        used[named] = used.get(named, 0) + 1
        if named != last:
            out.append(f"usemtl {named}")
            last = named
        refs = []
        for v, _ in corners:
            x, y, z = positions[v]
            out.append(f"v {x - centre[0]:.5f} {y - centre[1]:.5f} {z - centre[2]:.5f}")
            index += 1
            refs.append(str(index))
        out.append("f " + " ".join(refs))
        triangles += len(corners) - 2
    (OUT / f"cc0-{name}.obj").write_text("\n".join(out) + "\n", encoding="utf-8", newline="\n")
    size = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))
    return f"{name}: {triangles} triangles, {size[0]:.2f} x {size[1]:.2f} x {size[2]:.2f}, colours {dict(sorted(used.items(), key=lambda kv: -kv[1]))}"


def main() -> int:
    colours = palette()
    wanted = sys.argv[1:] or list(PROPS)
    for name in wanted:
        item, path, *rest = PROPS[name]
        print(convert(name, item, path, colours, rest[0] if rest else None))
    return 0


if __name__ == "__main__":
    sys.exit(main())
