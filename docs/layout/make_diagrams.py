"""Draws the layout box-out diagrams for docs/layout/LAYOUT.md.

    python docs/layout/make_diagrams.py            # writes the .svg files next to this script
    python docs/layout/make_diagrams.py --png      # and exports .png with Inkscape (on PATH or in Program Files)

Coordinates are world metres as the generator uses them: the plaza's centre is the origin, +x is
east, +z is north. Positions of what exists today are read from Editor/WorldBuild.*.cs by hand and
written here; the proposal's positions are this design's. Nothing in Unity reads this file.
"""
import math
import os
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))

# The site's palette, roughly (Spec/wirenook-palette.toml has the real values).
INK = "#1d1838"
PAPER = "#f6f3ff"
PLAZA = "#dcd8ee"
PAVING = "#c9c3e3"
STONE = "#6f6a93"
DUNGEON = "#4b4670"
GRASS = "#2a2f4d"
LAB = "#2f6db5"
ORANGE = "#ff7a1a"
PINK = "#ff5fa2"
MINT = "#4fd6a8"
BANANA = "#ffd84d"
LAVENDER = "#b39cff"
CYAN = "#3fd0ff"
RED = "#ff4b4b"
VIOLET = "#5a2ca0"
GREY = "#8d8aa6"


class Svg:
    def __init__(self, x0, x1, z0, z1, scale, title, margin=34, legend_height=0):
        self.x0, self.x1, self.z0, self.z1, self.s = x0, x1, z0, z1, scale
        self.m = margin
        self.w = (x1 - x0) * scale + 2 * margin
        self.h = (z1 - z0) * scale + 2 * margin + 30 + legend_height
        self.parts = []
        self.title = title
        self.tags = []
        self.legend_y = (z1 - z0) * scale + 2 * margin + 30

    def X(self, x):
        return self.m + (x - self.x0) * self.s

    def Y(self, z):
        return self.m + 30 + (self.z1 - z) * self.s

    def rect(self, x0, z0, x1, z1, fill, stroke=INK, sw=1.2, dash=None, opacity=1.0, rx=0):
        xa, xb = sorted((x0, x1))
        za, zb = sorted((z0, z1))
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.parts.append(
            f'<rect x="{self.X(xa):.1f}" y="{self.Y(zb):.1f}" width="{(xb - xa) * self.s:.1f}" height="{(zb - za) * self.s:.1f}" '
            f'rx="{rx}" fill="{fill}" fill-opacity="{opacity}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def circle(self, x, z, r, fill, stroke=INK, sw=1.2, dash=None, opacity=1.0, px=False):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        rr = r if px else r * self.s
        self.parts.append(f'<circle cx="{self.X(x):.1f}" cy="{self.Y(z):.1f}" r="{rr:.1f}" fill="{fill}" fill-opacity="{opacity}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def line(self, pts, stroke=INK, sw=2.0, dash=None, opacity=1.0):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        p = " ".join(f"{self.X(x):.1f},{self.Y(z):.1f}" for x, z in pts)
        self.parts.append(f'<polyline points="{p}" fill="none" stroke="{stroke}" stroke-width="{sw}" stroke-opacity="{opacity}" stroke-linecap="round" stroke-linejoin="round"{d}/>')

    def text(self, x, z, s, size=11, fill=INK, anchor="middle", weight="normal", px=False, italic=False):
        X = x if px else self.X(x)
        Y = z if px else self.Y(z)
        st = ' font-style="italic"' if italic else ""
        s = s.replace("&", "&amp;").replace("<", "&lt;")
        self.parts.append(f'<text x="{X:.1f}" y="{Y:.1f}" font-family="DejaVu Sans, Arial, sans-serif" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}"{st}>{s}</text>')

    def tag(self, x, z, letter, fill):
        """A tool's home: a round badge with a letter. Drawn after everything else."""
        self.tags.append((x, z, letter, fill))

    def _tag(self, x, z, letter, fill):
        self.circle(x, z, 9, fill, INK, 1.5, px=True)
        self.parts.append(f'<text x="{self.X(x):.1f}" y="{self.Y(z) + 4:.1f}" font-family="DejaVu Sans, Arial, sans-serif" font-size="11" font-weight="bold" fill="{INK}" text-anchor="middle">{letter}</text>')

    def grid(self, step=10):
        for x in range(int(math.ceil(self.x0 / step)) * step, int(self.x1) + 1, step):
            self.parts.append(f'<line x1="{self.X(x):.1f}" y1="{self.Y(self.z0):.1f}" x2="{self.X(x):.1f}" y2="{self.Y(self.z1):.1f}" stroke="#ffffff" stroke-opacity="0.06"/>')
        for z in range(int(math.ceil(self.z0 / step)) * step, int(self.z1) + 1, step):
            self.parts.append(f'<line x1="{self.X(self.x0):.1f}" y1="{self.Y(z):.1f}" x2="{self.X(self.x1):.1f}" y2="{self.Y(z):.1f}" stroke="#ffffff" stroke-opacity="0.06"/>')
        self.text(self.X(self.x1) - 4, self.Y(self.z0) - 6, f"grid: {step} m   +x east, +z north   origin: plaza centre", 10, "#c8c2ea", "end", px=True)
        # A north arrow and a scale bar.
        nx, ny = self.X(self.x1) - 24, self.Y(self.z1) + 30
        self.parts.append(f'<polygon points="{nx},{ny - 18} {nx - 7},{ny + 4} {nx + 7},{ny + 4}" fill="{PAPER}"/>')
        self.text(nx, ny + 18, "N", 11, PAPER, px=True, weight="bold")
        bx, by = self.X(self.x0) + 8, self.Y(self.z0) - 10
        self.parts.append(f'<rect x="{bx}" y="{by}" width="{20 * self.s}" height="5" fill="{PAPER}"/>')
        self.text(bx + 10 * self.s, by - 4, "20 m", 10, PAPER, px=True)

    def save(self, name):
        for t in self.tags:
            self._tag(*t)
        head = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w:.0f}" height="{self.h:.0f}" viewBox="0 0 {self.w:.0f} {self.h:.0f}">'
                f'<rect width="100%" height="100%" fill="#14102b"/>'
                f'<rect x="{self.m}" y="{self.m + 30}" width="{(self.x1 - self.x0) * self.s:.1f}" height="{(self.z1 - self.z0) * self.s:.1f}" fill="{GRASS}"/>'
                f'<text x="{self.m}" y="{self.m + 12}" font-family="DejaVu Sans, Arial, sans-serif" font-size="17" font-weight="bold" fill="{PAPER}">{self.title}</text>')
        path = os.path.join(HERE, name + ".svg")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(head + "\n" + "\n".join(self.parts) + "\n</svg>\n")
        return path


def legend(svg, items, columns=3):
    """items: (kind, colour, text) with kind 'box', 'tag:<letter>', 'line', 'dash'."""
    x0, y0 = svg.m, svg.legend_y + svg.m
    colw = ((svg.x1 - svg.x0) * svg.s) / columns
    for i, (kind, colour, text) in enumerate(items):
        cx = x0 + (i % columns) * colw
        cy = y0 + (i // columns) * 20
        if kind == "box":
            svg.parts.append(f'<rect x="{cx}" y="{cy - 10}" width="16" height="12" fill="{colour}" stroke="{INK}"/>')
        elif kind.startswith("tag:"):
            svg.parts.append(f'<circle cx="{cx + 8}" cy="{cy - 4}" r="8" fill="{colour}" stroke="{INK}" stroke-width="1.5"/>')
            svg.text(cx + 8, cy, kind[4:], 10, INK, px=True, weight="bold")
        elif kind == "line":
            svg.parts.append(f'<line x1="{cx}" y1="{cy - 4}" x2="{cx + 16}" y2="{cy - 4}" stroke="{colour}" stroke-width="3"/>')
        elif kind == "dash":
            svg.parts.append(f'<line x1="{cx}" y1="{cy - 4}" x2="{cx + 16}" y2="{cy - 4}" stroke="{colour}" stroke-width="2" stroke-dasharray="4 3"/>')
        svg.text(cx + 24, cy, text, 11, PAPER, "start", px=True)


# ---- what is shared by both maps ----

STALLS = [(-12 - 2.2 - 4.1 * (i // 2), 4.3 if i % 2 == 0 else -4.3) for i in range(9)]


def dungeon(svg, label=True):
    svg.rect(-9.2, 12.8, 9.2, 41.6, DUNGEON)                 # main hall, rooms A and B, the vault
    svg.rect(-15.2, 17.6, -9.0, 24.0, DUNGEON)                # garden wing
    svg.rect(9.0, 17.6, 15.2, 24.0, DUNGEON)                  # lantern hall
    svg.rect(9.2, 26.7, 12.4, 29.3, DUNGEON)                  # the store behind the cracked wall
    svg.line([(-9.2, 23.4), (9.2, 23.4)], "#2b2747", 2)
    svg.line([(-9.2, 35.0), (9.2, 35.0)], "#2b2747", 2)
    if label:
        svg.text(0, 30, "DUNGEON", 12, PAPER, weight="bold")
        svg.text(0, 27, "no words inside", 9, "#d7d2f0", italic=True)
        svg.text(-12.1, 21, "garden", 8, PAPER)
        svg.text(12.1, 21, "lanterns", 8, PAPER)


def light_rooms_and_gallery(svg):
    svg.rect(-33.5, -14.4, -6.0, -12.4, PAVING)
    for i in range(5):
        x = -33 + i * 5.6
        svg.rect(x, -24.0, x + 5.0, -15.0, STONE)
    svg.text(-19.8, -27.5, "LIGHT ROOMS (graphics tests; signs allowed)", 10, PAPER)
    svg.rect(7.0, -21.35, 27.0, -12.65, PAVING)
    svg.text(17, -17.3, "GALLERY", 11, INK, weight="bold")
    svg.text(17, -19.3, "render queues (signs allowed)", 9, INK)


def lab(svg, label=True):
    svg.rect(9.3, -7.7, 28.7, 7.7, PAVING)
    svg.rect(10.0, -7.0, 28.0, 7.0, LAB)
    svg.rect(18.25, 8.9, 29.75, 12.1, PAVING)                 # shape course
    for i in range(11):                                       # the emitters along the north side
        svg.rect(11.4 + 1.5 * i - 0.5, 5.1, 11.4 + 1.5 * i + 0.5, 6.1, INK, sw=0.5)
    svg.rect(13.6, -5.2, 18.0, -7.0, INK)                     # the lamp board
    svg.rect(19.0, -6.2, 26.0, -5.4, "#f0c040", sw=0.6)       # the range
    if label:
        svg.text(19, 1.0, "CONTACT LAB", 12, PAPER, weight="bold")
        svg.text(19, -1.6, "emitters, board, range, kiosk", 8.5, PAPER)
        svg.text(24, 10, "shape course", 8, INK)


def camp_and_yard(svg):
    svg.circle(-21.5, 13.5, 6.5, "#3b2f55")
    svg.circle(-21.5, 13.5, 1.2, ORANGE)
    svg.text(-21.5, 8.5, "CAMP", 10, PAPER, weight="bold")
    svg.rect(-36.0, 20.0, -17.0, 40.0, STONE)
    svg.rect(-24.0, 24.0, -19.0, 38.0, DUNGEON)               # the lane
    svg.rect(-36.0, 33.5, -30.5, 40.0, DUNGEON)               # the bay
    svg.text(-27, 29, "YARD", 12, PAPER, weight="bold")
    svg.text(-27, 26.5, "the tragedian's stage", 9, PAPER)


def street(svg, x_end=-36.0, stalls=True):
    svg.rect(x_end, -3.0, -11.0, 3.0, PAPER)
    if stalls:
        for x, z in STALLS:
            za, zb = (z - 0.45, z + 1.07) if z > 0 else (z - 1.07, z + 0.45)
            svg.rect(x - 1.8, za, x + 1.8, zb, LAVENDER, sw=0.8)


# ---- today ----

def current():
    s = Svg(-60, 45, -35, 48, 7, "wirenook.net today (as built at daed823)", legend_height=70)
    s.grid()
    s.circle(0, 8, 104, "none", "#ffffff", 1, "6 5", 0.25)
    dungeon(s)
    s.rect(-13.4, 9.5, 11.0, 13.1, PLAZA)                     # forecourt
    s.circle(0, 0, 11.5, PAVING)
    s.circle(0, 0, 11.0, PLAZA)
    s.circle(0, 0, 3.5, ORANGE, opacity=0.5)                  # the target
    s.circle(0, 0, 1.1, "#e8f6ff")
    s.text(0, -2.2, "Poly Bunyn", 8, INK)
    for i in range(10):
        a = math.radians(-140 + 280 * i / 9)
        s.circle(6.4 * math.sin(a), 6.4 * math.cos(a), 0.55, "#e8f6ff", sw=1)
    s.text(0, 6.9 if False else 4.4, "pedestal ring (10)", 8, INK)
    for i in range(5):
        s.circle(-4.3 - 1.85 * i, 10.9, 0.55, "#e8f6ff", sw=1)
    s.text(-8, 12.4, "game master row (5)", 8, INK)
    s.rect(-15.4, 13.0, -9.2, 17.4, PLAZA)
    s.text(-12.3, 15.2, "mirror", 8, INK)
    street(s)
    s.text(-23.5, 0, "PACKAGE STREET (9 stalls + avatar each)", 9, INK, weight="bold")
    s.rect(-38.0, -1.4, -37.0, 1.4, BANANA)
    s.text(-41.5, -3.0, "listing", 8, PAPER)
    s.tag(-38.2, 2.6, "K", "#ffe066")
    lab(s)
    s.rect(4.0, 9.0, 6.4, 10.2, "#9b6b3e")
    s.text(5.2, 7.7, "tool rack", 8, PAPER)
    s.rect(13.0, 8.6, 15.0, 10.2, ORANGE)
    s.text(14.0, 11.2, "grill", 8, PAPER)
    camp_and_yard(s)
    light_rooms_and_gallery(s)
    s.circle(0, -8.5, 0.9, MINT)
    s.text(0, -10.4, "spawn", 8, INK)
    s.rect(-2.7, -12.7, 2.7, -12.3, PAPER)
    s.text(0, -14.2, "welcome board", 8, PAPER)
    legend(s, [
        ("box", ORANGE, "Poly Bunyn's plinth (orange band)"),
        ("box", "#e8f6ff", "avatar pedestal"),
        ("tag:K", "#ffe066", "master key (golden carrot)"),
        ("dash", "#ffffff", "mountain ring, r 104 m about (0, 8)"),
        ("box", LAB, "contact lab grid"),
        ("box", DUNGEON, "dungeon stone"),
    ])
    return s.save("current")


# ---- the proposal ----

HALL = dict(x0=-90.0, x1=-46.0, z0=-14.0, z1=14.0)
BAYS_NORTH = [("tragedian", -66.0, -54.0, VIOLET), ("audience", -72.0, -66.0, LAVENDER), ("bot", -78.0, -72.0, CYAN), ("probe", -84.0, -78.0, GREY)]
BAYS_SOUTH = [("cass", -60.0, -54.0, PINK), ("adventure", -66.0, -60.0, ORANGE), ("lights", -72.0, -66.0, "#3a3456"), ("contacts", -78.0, -72.0, MINT), ("gaits", -84.0, -78.0, BANANA)]


def proposed():
    s = Svg(-96, 70, -66, 50, 6, "wirenook.net box-out: proposed districts, tool homes and sound zones", legend_height=110)
    s.grid()
    s.circle(0, 8, 104, "none", "#ffffff", 1, "6 5", 0.25)
    s.text(-60, 46, "keep mountains out of the west quarter (hall, long walk)", 9, "#d7d2f0", italic=True)

    # Paths first, so that everything sits on them.
    path = "#8f88b8"
    for pts in ([(0, -11), (0, -12.5)],
                [(-11, 0), (-46, 0)],                                  # plaza → market → hall gateway
                [(11, 0), (9.3, 0)],
                [(0, 11), (0, 12.8)],
                [(-7.8, -7.8), (-12, -12.4)],                          # to the light rooms
                [(7.8, -7.8), (12, -12.6)],                            # to the gallery
                [(-60, 14), (-52, 17.5), (-44, 19), (-36, 21)],        # stage path: hall → yard
                [(-15, 6), (-19, 9)],                                  # market → camp
                [(-12, -3), (-16, -6.2)]):                             # market → garden
        s.line(pts, path, 9, opacity=0.55)
    s.line([(27, -21.3), (34, -28), (42, -38), (50, -47), (58, -54)], "#8f88b8", 3, "1 9")   # stepping stones to the grill

    dungeon(s)
    s.rect(-13.4, 9.5, 11.0, 13.1, PLAZA)
    s.text(-6.0, 11.3, "forecourt (no pedestals)", 8, INK)
    # Workshop: a lean-to against the dungeon's front east wall.
    s.rect(3.0, 9.6, 11.0, 13.0, "#9b6b3e")
    s.text(7.0, 11.0, "WORKSHOP", 8, PAPER, weight="bold")
    s.tag(5.0, 8.3, "R", "#c0c0d0")
    s.tag(9.2, 8.3, "M", "#c58a52")

    # Plaza: the bunny, benches, the spawn.
    s.circle(0, 0, 11.5, PAVING)
    s.circle(0, 0, 11.0, PLAZA)
    s.circle(0, 0, 1.15, ORANGE)
    s.circle(0, 0, 0.75, "#f6f6f6")
    s.text(0, 2.3, "Stanford bunny", 8, INK)
    for i in range(6):
        a = math.radians(30 + 60 * i)
        x, z = 7.6 * math.sin(a), 7.6 * math.cos(a)
        s.rect(x - 1.0, z - 0.3, x + 1.0, z + 0.3, "#9b6b3e", sw=0.6)
    s.text(0, 4.6, "PLAZA", 9, INK, weight="bold")
    s.circle(0, -8.5, 0.9, MINT)
    s.text(0, -10.2, "spawn", 8, INK)
    s.rect(-2.7, -12.7, 2.7, -12.3, PAPER)
    s.text(0, -14.0, "welcome", 8, PAPER)
    # Ice lolly cart at the plaza's south-west rim, by the garden.
    s.rect(-10.4, -6.6, -8.4, -5.4, CYAN)
    s.tag(-9.4, -4.4, "I", CYAN)

    # Market street, extended to the hall's gateway.
    street(s, x_end=-46.0)
    s.text(-27, 0, "MARKET: package stalls", 9, INK, weight="bold")
    s.rect(-46.0, -3.6, -45.0, -1.2, BANANA)
    s.text(-41, -2.6, "listing", 7.5, INK)
    s.tag(-44.0, -5.4, "K", "#ffe066")

    # Garden strip between the market's south stalls and the light rooms' porch.
    s.rect(-36.0, -11.8, -13.0, -6.2, "#2f5a3a")
    for i in range(5):
        x = -27.5 + 2.6 * i
        s.rect(x, -10.4, x + 1.8, -7.6, "#5a8a3a", sw=0.6)
    s.circle(-16.2, -9.0, 0.9, CYAN)
    s.tag(-16.2, -9.0, "W", CYAN)
    s.circle(-32.5, -9.0, 2.0, "#e6d6b0")
    s.tag(-32.5, -9.0, "F", PINK)
    s.text(-24.5, -6.9, "GARDEN", 8.5, PAPER, weight="bold")

    lab(s)
    s.rect(8.7, -8.4, 29.6, 12.6, "none", RED, 1.6, "6 4")
    s.text(29.8, 13.6, "lab bounds: loadout cleared on exit", 8, RED, "end")
    camp_and_yard(s)
    s.tag(-18.6, 15.6, "T", ORANGE)
    light_rooms_and_gallery(s)

    # The hall.
    h = HALL
    s.rect(h["x0"], h["z0"], h["x1"], h["z1"], "#3c3760")
    s.rect(-54.0, -6.0, -84.0, 6.0, PLAZA)                   # the nave
    s.rect(-54.0, -6.0, -46.0, 6.0, PAVING)                  # the foyer
    s.rect(-52.6, -5.0, -51.8, 5.0, PAPER)                   # the feature table, facing east
    s.text(-49.6, 6.8, "feature table", 8, PAPER)
    for name, xa, xb, col in BAYS_NORTH:
        s.rect(xa, 6.0, xb, 14.0, col, opacity=0.85)
        s.text((xa + xb) / 2, 10.0, name, 7.5, INK if col not in (VIOLET, GREY) else PAPER)
    for name, xa, xb, col in BAYS_SOUTH:
        s.rect(xa, -14.0, xb, -6.0, col, opacity=0.85)
        s.text((xa + xb) / 2, -10.0, name, 7.5, INK if col != "#3a3456" else PAPER)
    s.rect(-90.0, -6.0, -84.0, 6.0, "#7a74a8")
    s.text(-87, 0, "mirror", 8, PAPER)
    s.text(-69, 0.8, "AVATAR HALL", 11, INK, weight="bold")
    s.text(-69, -1.8, "nave = catwalk toward the mirror", 8, INK)
    s.rect(-90.0, 16.0, -54.0, 19.0, "#57507e")
    for i in range(8):
        s.line([(-56 - 4.5 * i, 16.0), (-56 - 4.5 * i, 19.0)], PAPER, 1.2)
    s.text(-72, 20.4, "LONG WALK: dash lane, 5 m stripes", 8, PAPER)
    s.circle(-92.5, 17.5, 1.6, STONE)
    s.text(-92.5, 21.2, "flight pillar", 7.5, PAPER)

    # The grill, far away.
    s.circle(62, -58, 6.0, "#2f3a2f")
    s.circle(62, -58, 0.9, ORANGE)
    s.text(62, -62.0, "the grill (hidden)", 8, PAPER)
    s.circle(62, -58, 2.5, "none", "#cfcfe0", 1, "2 2")
    s.text(48, -50.5, "smoke over the trees", 7.5, "#cfcfe0", italic=True)

    # Sound zones.
    snd = "#ffd84d"
    for x, z, r in ((0, 3, 30), (-24, 12, 22), (20, -4, 22)):
        s.circle(x, z, r, "none", snd, 1, "3 5", 0.5)
    s.circle(0, 26.5, 9, "none", snd, 1.2, "3 5", 0.8)
    s.circle(-21.5, 13.5, 1.5, "none", snd, 1.2, "3 5", 0.8)
    s.circle(-16.2, -9.0, 4, "none", snd, 1.2, "3 5", 0.8)
    s.circle(-68, 0, 12, "none", snd, 1.2, "3 5", 0.8)
    s.circle(62, -58, 8, "none", snd, 1.2, "3 5", 0.8)

    legend(s, [
        ("tag:T", ORANGE, "torch (unlit; light it at the campfire)"),
        ("tag:I", CYAN, "ice lolly (freezer cart)"),
        ("tag:W", CYAN, "watering can (well)"),
        ("tag:F", PINK, "paper fan (gazebo tea table)"),
        ("tag:R", "#c0c0d0", "wrench (workshop bench)"),
        ("tag:M", "#c58a52", "mallet (workshop anvil, spare planks)"),
        ("tag:K", "#ffe066", "master key (golden carrot)"),
        ("dash", RED, "lab bounds (contact test gear stays in)"),
        ("dash", "#ffd84d", "sound zone (CC0 beds and points)"),
        ("line", path, "path"),
        ("dash", "#8f88b8", "stepping stones to the grill"),
        ("box", "#3c3760", "avatar hall (pedestals + tutorials)"),
    ])
    return s.save("proposed")


def hall():
    s = Svg(-95, -42, -17, 23, 15, "Avatar Hall: bays, feature table, Long Walk (west quarter)", legend_height=10)
    s.grid(step=5)
    h = HALL
    s.rect(h["x0"], h["z0"], h["x1"], h["z1"], "#3c3760", sw=2)
    s.rect(-84.0, -6.0, -54.0, 6.0, PLAZA)
    s.rect(-54.0, -6.0, -46.0, 6.0, PAVING)
    s.rect(-46.0, -3.0, -42.0, 3.0, PAPER)
    s.text(-44, 3.8, "from the market", 8, PAPER)
    s.circle(-46.0, 3.6, 0.45, STONE)
    s.circle(-46.0, -3.6, 0.45, STONE)
    s.rect(-46.0, -4.4, -45.4, -2.0, BANANA)
    s.text(-43.6, -5.0, "listing board", 7.5, PAPER)
    # Feature table: a freestanding wall, read from the east as you come in.
    s.rect(-52.6, -5.0, -51.8, 5.0, PAPER, sw=1.5)
    s.text(-50.8, 0.0, "FEATURE", 8, INK, "start", weight="bold")
    s.text(-50.8, -1.2, "TABLE", 8, INK, "start", weight="bold")
    s.text(-50.8, -2.6, "10 x 5 m, faces east", 7, INK, "start")

    bay_notes = {
        "tragedian": ["T + T-crypt + T-desktop pedestals", "presence diagram (3 x 2 m)", "menu boards: place, pause,", "dice/notice, afflictions, block,", "dash, flight, seat; fountain", "→ door north to the yard"],
        "audience": ["pedestal", "eye/ear legend board", "bleacher seats"],
        "bot": ["bot + contacts pedestals", "party tricks, campfire,", "afflictions board"],
        "probe": ["probe pedestal", "(debug; no tutorial)"],
        "cass": ["cass + cass-shuffle", "party tricks, shuffle", "vanish + outfits boards"],
        "adventure": ["cass adventure", "stepladder shelf, seat,", "laser, megaphone, portal pit"],
        "lights": ["flashlight + lantern", "dark nook (no light)", "lit only by the avatar"],
        "contacts": ["cass + wirenook contacts", "tester, darts, shield,", "marshmallow; → the lab"],
        "gaits": ["cass gaits, lite, cyber", "gait sampler board", "catwalk = the nave"],
    }
    for name, xa, xb, col in BAYS_NORTH:
        s.rect(xa, 6.0, xb, 14.0, col, opacity=0.9)
        dark = col in (VIOLET, GREY)
        s.text((xa + xb) / 2, 13.0, name.upper(), 9, PAPER if dark else INK, weight="bold")
        for i, line in enumerate(bay_notes[name]):
            s.text((xa + xb) / 2, 11.9 - i * 0.85, line, 6.8, PAPER if dark else INK)
        s.circle((xa + xb) / 2, 6.9, 0.55, "#e8f6ff", sw=1)
    for name, xa, xb, col in BAYS_SOUTH:
        s.rect(xa, -14.0, xb, -6.0, col, opacity=0.9)
        dark = col == "#3a3456"
        s.text((xa + xb) / 2, -8.6, name.upper(), 9, PAPER if dark else INK, weight="bold")
        for i, line in enumerate(bay_notes[name]):
            s.text((xa + xb) / 2, -9.7 - i * 0.85, line, 6.8, PAPER if dark else INK)
        s.circle((xa + xb) / 2, -6.9, 0.55, "#e8f6ff", sw=1)
    s.rect(-66.0, 14.0, -62.0, 14.6, PAPER)
    s.text(-64, 15.3, "door to the stage path", 7, PAPER)
    s.rect(-90.0, -6.0, -84.0, 6.0, "#7a74a8")
    s.rect(-89.8, -3.0, -89.4, 3.0, CYAN)
    s.text(-87, 0.5, "MIRROR", 8, PAPER, weight="bold")
    s.text(-87, -0.7, "off; per-player", 6.5, PAPER)
    s.text(-87, -1.7, "switch", 6.5, PAPER)
    s.text(-69, 0.4, "NAVE (12 m)", 10, INK, weight="bold")
    s.text(-69, -1.0, "walk west toward the mirror to see your gait", 7.5, INK)
    s.line([(-56, -3.8), (-82, -3.8)], "#8f88b8", 2, "1 6")
    s.rect(-90.0, 16.0, -54.0, 19.0, "#57507e")
    for i in range(8):
        s.line([(-56 - 4.5 * i, 16.0), (-56 - 4.5 * i, 19.0)], PAPER, 1.2)
    s.text(-72, 20.0, "LONG WALK: dash lane with a stripe every 5 m (no numbers)", 8, PAPER)
    s.circle(-92.5, 17.5, 1.6, STONE)
    s.text(-92.5, 20.0, "flight pillar", 7, PAPER)
    s.text(-92.5, 15.0, "ledge at 5 m", 6.5, PAPER)
    return s.save("hall")


def sky():
    """A section from the plaza to the horizon, not to scale."""
    w, hgt = 1000, 430
    p = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{hgt}" viewBox="0 0 {w} {hgt}">',
         '<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">'
         '<stop offset="0" stop-color="#140c3a"/><stop offset="0.75" stop-color="#3b2a86"/><stop offset="1" stop-color="#8a76d8"/></linearGradient></defs>',
         f'<rect width="{w}" height="{hgt}" fill="url(#sky)"/>']

    def t(x, y, s, size=12, fill=PAPER, anchor="middle", weight="normal"):
        p.append(f'<text x="{x}" y="{y}" font-family="DejaVu Sans, Arial, sans-serif" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}">{s}</text>')

    ground = 330
    t(20, 26, "Sky and horizon: section from the plaza outward (not to scale)", 17, PAPER, "start", "bold")
    # Stars and the moon as the skybox shader draws them.
    import random
    rnd = random.Random(7)
    for _ in range(90):
        x, y = rnd.uniform(10, w - 10), rnd.uniform(40, 230)
        p.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{rnd.choice([1, 1, 1.5, 2])}" fill="#fff6c8" fill-opacity="{rnd.uniform(0.4, 1):.2f}"/>')
    p.append('<circle cx="760" cy="90" r="34" fill="#fff3b0"/><circle cx="760" cy="90" r="60" fill="#fff3b0" fill-opacity="0.12"/>')
    t(712, 84, "moon: a disc in the skybox shader,", 11, PAPER, "end")
    t(712, 99, "sampled in its own frame (no pole, no seam)", 11, PAPER, "end")
    t(40, 60, "sky: gradient by view direction, stars by a 3D hash", 11, PAPER, "start")
    t(40, 75, "of the direction: no texture, no UVs, so no seam and no pinch", 11, PAPER, "start")
    # Clouds ring.
    for x, y, s in ((300, 170, 1.0), (470, 150, 1.4), (620, 185, 0.9), (880, 160, 1.2)):
        p.append(f'<ellipse cx="{x}" cy="{y}" rx="{46 * s:.0f}" ry="{14 * s:.0f}" fill="#b9aef0"/><ellipse cx="{x - 18 * s:.0f}" cy="{y - 9 * s:.0f}" rx="{22 * s:.0f}" ry="{12 * s:.0f}" fill="#d3cbff"/>')
    t(470, 120, "clouds: 10 low-poly meshes, r 90–170 m, 35–60 m up, one opaque material, drift in the vertex shader", 11)
    # Far hills band, mountains, trees, plaza.
    p.append(f'<polygon points="560,{ground} 600,{ground - 38} 640,{ground - 22} 690,{ground - 52} 740,{ground - 30} 800,{ground - 60} 860,{ground - 28} 920,{ground - 46} 990,{ground - 20} 990,{ground}" fill="#4a3d8a"/>')
    t(850, ground - 70, "far hills ring r 230–260 m", 11)
    t(850, ground - 56, "6–20 m, vertex colour, unlit, no grain", 10)
    p.append(f'<polygon points="300,{ground} 380,{ground - 120} 470,{ground} " fill="#5b5596"/><polygon points="380,{ground - 120} 360,{ground - 90} 395,{ground - 92}" fill="#d6d2f4"/>')
    p.append(f'<polygon points="420,{ground} 500,{ground - 90} 580,{ground}" fill="#4f4a88"/>')
    t(400, ground - 132, "mountains r 104–120 m (kept)", 11)
    for x in (150, 175, 205, 240, 268):
        p.append(f'<polygon points="{x},{ground} {x + 9},{ground - 28} {x + 18},{ground}" fill="#3fb3c8"/>')
    t(210, ground - 40, "pines 30–92 m", 10)
    p.append(f'<rect x="0" y="{ground}" width="{w}" height="{hgt - ground}" fill="#262342"/>')
    p.append(f'<rect x="20" y="{ground - 6}" width="90" height="6" fill="{PLAZA}"/>')
    p.append(f'<circle cx="55" cy="{ground - 16}" r="7" fill="#f6f6f6"/>')
    t(65, ground + 22, "plaza", 11)
    t(500, ground + 22, "ground: today a 280 m box; add a flat ring out to 270 m under the far hills so no edge shows", 11)
    t(500, ground + 42, "sky colour below the horizon = the far hills' base colour, so the join cannot show a line", 11)
    t(500, ground + 62, "reference camera: near 0.05 m, far 600 m (everything above is inside it)", 11)
    p.append("</svg>")
    path = os.path.join(HERE, "sky.svg")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(p) + "\n")
    return path


def construction():
    """Sections of a sign, a stall's back corner and a floor's layers, before and after."""
    w, hgt = 1000, 640
    p = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{hgt}" viewBox="0 0 {w} {hgt}">',
         f'<rect width="{w}" height="{hgt}" fill="#14102b"/>']

    def t(x, y, s, size=12, fill=PAPER, anchor="start", weight="normal"):
        s = s.replace("&", "&amp;").replace("<", "&lt;")
        p.append(f'<text x="{x:.1f}" y="{y:.1f}" font-family="DejaVu Sans, Arial, sans-serif" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}">{s}</text>')

    def box(x0, y0, x1, y1, fill, op=1.0, stroke="#ffffff", sw=0.8):
        xa, xb = sorted((x0, x1))
        ya, yb = sorted((y0, y1))
        p.append(f'<rect x="{xa:.1f}" y="{ya:.1f}" width="{xb - xa:.1f}" height="{yb - ya:.1f}" fill="{fill}" fill-opacity="{op}" stroke="{stroke}" stroke-opacity="0.5" stroke-width="{sw}"/>')

    def arrow(x0, y0, x1, y1, colour=PAPER):
        p.append(f'<line x1="{x0}" y1="{y0}" x2="{x1}" y2="{y1}" stroke="{colour}" stroke-width="2"/>')
        a = math.atan2(y1 - y0, x1 - x0)
        for da in (2.6, -2.6):
            p.append(f'<line x1="{x1}" y1="{y1}" x2="{x1 + 8 * math.cos(a + da):.1f}" y2="{y1 + 8 * math.sin(a + da):.1f}" stroke="{colour}" stroke-width="2"/>')

    t(20, 30, "Why seams and flicker show, and how the parts should be built instead", 17, weight="bold")

    # 1. The sign: depth (z, cm) runs left to right, height (y, cm) up. Viewer on the left.
    t(20, 62, "1. A pedestal sign (WorldKit.Sign) cut through its depth", 13, weight="bold")
    t(20, 78, "front viewer on the left, the back on the right; 1 cm deep = 10 px, 1 cm high = 3 px", 10, "#c8c2ea")

    def sign(ox, after):
        Z = lambda z: ox + (z + 4) * 10
        Y = lambda y: 205 - y * 3
        if not after:
            box(Z(2), Y(10), Z(6), Y(-28), VIOLET, 0.9)          # shadow: z 2..6, 9 cm lower
            box(Z(-1.5), Y(19), Z(3.5), Y(-19), INK, 0.95)        # edge: z -1.5..3.5, 4 cm larger
            box(Z(-2.5), Y(15), Z(1.5), Y(-15), "#e8f6ff", 1.0)   # face: z -2.5..1.5
            t(Z(-2.5) - 6, Y(0) + 4, "face", 10, PAPER, "end")
            t(Z(6) + 6, Y(-24), "shadow box", 10)
            t(Z(3.5) + 6, Y(17), "edge box", 10)
            t(Z(1), Y(-34), "today: three overlapping boxes", 11, PAPER, "middle", "bold")
        else:
            box(Z(-2.5), Y(19), Z(3.5), Y(-19), INK, 0.95)
            box(Z(-2.5), Y(15), Z(-2.1), Y(-15), "#e8f6ff", 1.0, "none")
            p.append(f'<line x1="{Z(3.8):.1f}" y1="{Y(10):.1f}" x2="{Z(3.8):.1f}" y2="{Y(-28):.1f}" stroke="{VIOLET}" stroke-width="3"/>')
            t(Z(-2.5) - 6, Y(0) + 4, "face (painted)", 10, PAPER, "end")
            t(Z(4.4), Y(-10), "shadow card behind,", 10)
            t(Z(4.4), Y(-14) + 4, "faces the front only", 10)
            t(Z(0.5), Y(-34), "instead: one closed slab", 11, PAPER, "middle", "bold")
        arrow(Z(-9), Y(-10), Z(-5), Y(-10))

    sign(70, False)
    sign(330, True)
    t(20, 330, "From behind, today's sign shows the violet shadow box with an ink L-strip 4 to 9 cm wide along two edges, and", 11)
    t(20, 346, "the boxes' sides cross each other: thin, differently lit strips that alias into lines from a distance.", 11)
    t(20, 362, "Instead: the slab is closed and has a plain back; the face is its front; the drop shadow is a card that faces", 11)
    t(20, 378, "the front from just behind the slab, so it shows past the edge from the front and is culled from behind.", 11)

    # 2. The stall's back corner, in plan. x (cm) to the right, z (cm) up; the street is below, the back above.
    t(600, 62, "2. A stall's back corner, from above", 13, weight="bold")
    t(600, 78, "Stalls in WorldBuild.Hub.cs; 1 cm = 3.5 px", 10, "#c8c2ea")

    def corner(ox, after):
        X = lambda x: ox + (x - 160) * 3.5
        Z = lambda z: 305 - (z - 60) * 3.5
        if not after:
            box(X(160), Z(107.5), X(180), Z(92.5), "#9a8fd0", 0.95)       # back, ends at x 180
            box(X(174), Z(105), X(186), Z(60), "#cbbff5", 0.85)          # side, x 174..186, to z 105
            t(X(173), 322, "today", 11, PAPER, "middle", "bold")
        else:
            box(X(160), Z(107.5), X(186), Z(92.5), "#9a8fd0", 0.95)       # back runs the full width
            box(X(174), Z(92.5), X(186), Z(60), "#cbbff5", 0.85)          # side butts into it
            t(X(173), 322, "instead", 11, PAPER, "middle", "bold")
        arrow(X(180), Z(123), X(180), Z(111))
        t(X(183), Z(118), "seen from behind", 9, "#c8c2ea")

    corner(610, False)
    corner(800, True)
    t(600, 345, "Today the 12 cm side runs 6 cm past the back's end and", 11)
    t(600, 361, "stops 2.5 cm short of its rear face: a step of two greys", 11)
    t(600, 377, "seen from behind (arrow), with the awning's violet slab", 11)
    t(600, 393, "under it. Instead the back runs the full width and the", 11)
    t(600, 409, "sides butt into it; touching faces face each other.", 11)

    # 3. Floors.
    t(20, 430, "3. Floors laid over floors, in one plane, told apart by lifts one depth step apart", 13, weight="bold")
    fy = 470
    box(40, fy + 42, 440, fy + 56, "#2a2f4d", 1, "#ffffff")
    box(60, fy + 28, 420, fy + 42, PAVING, 1, INK)
    box(100, fy + 14, 380, fy + 28, PLAZA, 1, INK)
    box(140, fy, 340, fy + 14, LAB, 1, INK)
    t(450, fy + 10, "lab floor, lift -4", 10)
    t(450, fy + 24, "paving, lift -3", 10)
    t(450, fy + 38, "rim, lift -1", 10)
    t(450, fy + 52, "ground", 10)
    t(40, fy + 86, "Drawn apart here; in the world all four tops are one plane. A 25 m floor is two triangles,", 11)
    t(40, fy + 102, "and their depth error at a distance is more than the one step between two lifts.", 11)
    box(600, fy + 28, 680, fy + 42, PAVING, 1, INK)
    box(680, fy + 28, 880, fy + 42, LAB, 1, INK)
    box(880, fy + 28, 960, fy + 42, PAVING, 1, INK)
    for x in range(680, 881, 40):
        p.append(f'<line x1="{x}" y1="{fy + 28}" x2="{x}" y2="{fy + 42}" stroke="{INK}" stroke-width="1"/>')
    t(600, fy + 86, "Instead: a rim is a frame round a hole the floor fills,", 11)
    t(600, fy + 102, "big floors are cut into 4 m tiles, and any lift left is 16 steps.", 11)
    p.append("</svg>")
    path = os.path.join(HERE, "construction.svg")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(p) + "\n")
    return path


def inkscape():
    found = shutil.which("inkscape")
    if found:
        return found
    for guess in (r"C:\Program Files\Inkscape\bin\inkscape.com", r"C:\Program Files\Inkscape\bin\inkscape.exe"):
        if os.path.exists(guess):
            return guess
    return None


def main():
    paths = [current(), proposed(), hall(), sky(), construction()]
    for path in paths:
        print("wrote", os.path.relpath(path, HERE))
    if "--png" in sys.argv:
        exe = inkscape()
        if exe is None:
            sys.exit("no Inkscape found for --png")
        for path in paths:
            png = path[:-4] + ".png"
            subprocess.run([exe, path, "--export-type=png", f"--export-filename={png}", "--export-dpi=96"], check=True,
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            print("wrote", os.path.relpath(png, HERE))


if __name__ == "__main__":
    main()
