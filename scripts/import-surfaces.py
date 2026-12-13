#!/usr/bin/env python3
"""Floors, walls and metals from the local CC0 mirror, packed for the world's Surface shader.

    scripts/import-surfaces.py [name ...]      (needs the mirror at http://cc0.cor.home and Pillow)

Each surface below is an ambientCG or Poly Haven material (CC0). Its maps are fetched into
dist/cc0/ (git ignores it) and packed into two pictures in the package's Textures/surface/:

  <name>.jpg       the colour, with the ambient occlusion multiplied in
  <name>-map.jpg   red and green: the normal (OpenGL, +Y up); blue: the roughness

The size is the surface's own: a floor you stand on gets more than a trim. CREDITS.md names the
sources. The downloaded files are pictures, read and never run.
"""
import io
import json
import pathlib
import sys
import urllib.parse
import urllib.request

from PIL import Image, ImageChops

WORLD = pathlib.Path(__file__).resolve().parent.parent
OUT = WORLD / "Packages/net.wirenook.world/Textures/surface"
CACHE = WORLD / "dist/cc0"
MIRROR = "http://cc0.cor.home"

# name: (the material's name on the mirror, its pack, how many pixels a side)
SURFACES = {
    "marble": ("Marble 012", "ambientcg-materials", 1024),
    "marble-lilac": ("Marble 003", "ambientcg-materials", 1024),
    "marble-rose": ("Marble 010", "ambientcg-materials", 512),
    "marble-navy": ("Marble 023", "ambientcg-materials", 1024),
    "marble-amber": ("Marble 022", "ambientcg-materials", 512),
    "marble-green": ("Marble 009", "ambientcg-materials", 512),
    "onyx-teal": ("Onyx 011", "ambientcg-materials", 512),
    "terrazzo": ("Terrazzo 007", "ambientcg-materials", 1024),
    "terrazzo-night": ("Terrazzo 015", "ambientcg-materials", 512),
    "checker": ("Tiles 012", "ambientcg-materials", 512),
    "mosaic": ("Tiles 019", "ambientcg-materials", 1024),
    "tactile": ("Tactile Paving 002", "ambientcg-materials", 512),
    "plate": ("Diamond Plate 008 A", "ambientcg-materials", 512),
    "carpet": ("Carpet 012", "ambientcg-materials", 512),
    "teddy": ("Curly Teddy Natural", "polyhaven-textures", 1024),
    "parquet": ("Herringbone Parquet", "polyhaven-textures", 1024),
    "plaster": ("Beige Wall 001", "polyhaven-textures", 512),
    "concrete": ("Concrete Slab Wall", "polyhaven-textures", 1024),
    "asphalt": ("Asphalt Floor", "polyhaven-textures", 512),
}


def get(path: str) -> bytes:
    kept = CACHE / path
    if not kept.exists():
        kept.parent.mkdir(parents=True, exist_ok=True)
        with urllib.request.urlopen(MIRROR + "/" + urllib.parse.quote(path)) as reply:
            kept.write_bytes(reply.read())
    return kept.read_bytes()


def picture(path: str, size: int, mode: str) -> Image.Image:
    return Image.open(io.BytesIO(get(path))).convert(mode).resize((size, size), Image.LANCZOS)


def main() -> None:
    wanted = sys.argv[1:] or list(SURFACES)
    packs: dict[str, list] = {}
    OUT.mkdir(parents=True, exist_ok=True)
    for name in wanted:
        title, pack, size = SURFACES[name]
        if pack not in packs:
            found = json.loads(get(f"index/by-pack/{pack}.json"))
            packs[pack] = found["items"] if isinstance(found, dict) else found
        record = next(item for item in packs[pack] if item["name"] == title)
        files = [entry["file"] for entry in record["formats"].values()]
        for entry in record["formats"].values():
            files += entry.get("deps", [])

        def find(*marks: str) -> str | None:
            for mark in marks:
                for file in files:
                    if mark in file.lower() and file.lower().endswith((".jpg", ".png")):
                        return file
            return None

        colour = picture(find("_color", "_diff", "_col_"), size, "RGB")
        normal = picture(find("_normalgl", "_nor_gl"), size, "RGB")
        rough = find("_roughness", "_rough", "_arm_")
        occlusion = find("_ambientocclusion", "_ao_", "_arm_")
        roughness = picture(rough, size, "RGB").split()[1] if rough else Image.new("L", (size, size), 128)
        if occlusion:
            shade = picture(occlusion, size, "RGB").split()[0]
            colour = ImageChops.multiply(colour, Image.merge("RGB", [shade] * 3))
        red, green, _ = normal.split()
        if name in ("carpet", "teddy"):
            # Its pile and nothing of its colour, light enough to be tinted any way.
            grey = colour.convert("L")
            mean = max(1, grey.resize((1, 1), Image.BOX).getpixel((0, 0)))
            base, depth = (190, 120) if name == "carpet" else (214, 70)
            grey = grey.point(lambda v: max(0, min(255, round(base + (v - mean) * depth / mean))))
            colour = Image.merge("RGB", [grey] * 3)
        colour.save(OUT / f"{name}.jpg", quality=90, subsampling=0)
        Image.merge("RGB", [red, green, roughness]).save(OUT / f"{name}-map.jpg", quality=92, subsampling=0)
        average = colour.resize((1, 1), Image.BOX).getpixel((0, 0))
        print(f"{name}: {record['id']}, {size} px, average {average}, {record.get('url', '')}")


if __name__ == "__main__":
    main()
