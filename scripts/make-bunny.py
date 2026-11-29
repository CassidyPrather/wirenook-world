#!/usr/bin/env python3
"""The Stanford bunny for the plaza's plinth, made low-poly.

    scripts/make-bunny.py      (needs Blender: BLENDER, or Blender 5.0 where the Foundation installs it)

Takes the bunny from the Stanford 3D Scanning Repository (bunny.tar.gz, the zippered reconstruction
at its third resolution, fetched into dist/stanford/, which git ignores), decimates it in Blender to
about 1,500 triangles, and writes Packages/net.wirenook.world/Meshes~/stanford-bunny.obj in the
world's own form: each face one palette colour (`usemtl`), ice and lavender in turn by facet so the
faces read apart, standing on y = 0, centred, its nose towards -Z, one metre tall. WorldProps reads it.

The bunny is the Stanford Computer Graphics Laboratory's, used under the repository's terms
(free, non-commercial, with credit): CREDITS.md.
"""
import os
import pathlib
import subprocess
import sys
import tarfile
import urllib.request

WORLD = pathlib.Path(__file__).resolve().parent.parent
CACHE = WORLD / "dist/stanford"
OUT = WORLD / "Packages/net.wirenook.world/Meshes~/stanford-bunny.obj"
SOURCE = "https://graphics.stanford.edu/pub/3Dscanrep/bunny.tar.gz"
MEMBER = "bunny/reconstruction/bun_zipper_res3.ply"
TARGET_FACES = 1500

# Run inside Blender: import, decimate, export as plain OBJ.
BLENDER_SCRIPT = r"""
import bpy, sys
ply, obj, faces = sys.argv[-3], sys.argv[-2], int(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.ply_import(filepath=ply)
bunny = bpy.context.selected_objects[0]
bpy.context.view_layer.objects.active = bunny
modifier = bunny.modifiers.new("decimate", "DECIMATE")
modifier.ratio = faces / len(bunny.data.polygons)
bpy.ops.object.modifier_apply(modifier=modifier.name)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.wm.obj_export(filepath=obj, export_selected_objects=False, export_materials=False, export_normals=False,
                      export_uv=False, forward_axis="Y", up_axis="Z", apply_modifiers=True)
"""


def blender() -> str:
    found = os.environ.get("BLENDER") or r"C:\Program Files\Blender Foundation\Blender 5.0\blender.exe"
    if not pathlib.Path(found).exists():
        sys.exit("make-bunny: no Blender; set BLENDER")
    return found


def main() -> int:
    CACHE.mkdir(parents=True, exist_ok=True)
    archive = CACHE / "bunny.tar.gz"
    if not archive.exists():
        with urllib.request.urlopen(SOURCE, timeout=180) as response:
            archive.write_bytes(response.read())
    ply = CACHE / "bun_zipper_res3.ply"
    if not ply.exists():
        with tarfile.open(archive) as tar:
            ply.write_bytes(tar.extractfile(MEMBER).read())

    script, raw = CACHE / "decimate.py", CACHE / "decimated.obj"
    script.write_text(BLENDER_SCRIPT, encoding="utf-8")
    subprocess.run([blender(), "--background", "--factory-startup", "--python", str(script), "--",
                    str(ply), str(raw), str(TARGET_FACES)], check=True, capture_output=True)

    positions, faces = [], []
    for line in raw.read_text(encoding="utf-8").splitlines():
        parts = line.split()
        if parts and parts[0] == "v":
            positions.append([float(v) for v in parts[1:4]])
        elif parts and parts[0] == "f":
            faces.append([int(corner.split("/")[0]) - 1 for corner in parts[1:]])

    xs, ys, zs = ([p[i] for p in positions] for i in range(3))
    scale = 1.0 / (max(ys) - min(ys))
    centre = ((min(xs) + max(xs)) / 2, min(ys), (min(zs) + max(zs)) / 2)
    lines = ["# The Stanford bunny (Stanford Computer Graphics Laboratory, Stanford 3D Scanning Repository), "
             "decimated by scripts/make-bunny.py. Used under the repository's terms: free, non-commercial, credited."]
    index = 0
    for number, face in enumerate(faces):
        # Ice, with every third facet lavender: flat faces in two colours read as facets from afar.
        lines.append("usemtl " + ("lavender" if number % 3 == 0 else "ice"))
        refs = []
        for corner in face:
            x, y, z = positions[corner]
            lines.append(f"v {(x - centre[0]) * scale:.5f} {(y - centre[1]) * scale:.5f} {(z - centre[2]) * scale:.5f}")
            index += 1
            refs.append(str(index))
        lines.append("f " + " ".join(refs))
    OUT.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    print(f"make-bunny: {len(faces)} triangles into {OUT.relative_to(WORLD).as_posix()}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
