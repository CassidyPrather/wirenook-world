#!/usr/bin/env python3
"""Makes the world's recorded loops from their CC0 sources and measures each one's seam.

Usage: scripts/make-recorded-sounds.py    (needs ffmpeg on PATH and numpy)

Every loop is its source (or a stretch of it) with its last `fade` seconds faded into its first,
so the end of the file runs on into its start. Then each is decoded again and measured: how loud
it is, and how the 50 ms either side of the seam and the one step across it compare with the rest.
"""
import pathlib
import subprocess
import sys

import numpy

# The sources are not in this repository (CREDITS.md says where each came from). They are looked
# for where they were on the day: beside the checkout that mounts this repository as a module.
WORLD = pathlib.Path(__file__).resolve().parent.parent
ROOT = WORLD.parent.parent
LIBRARY = ROOT / "dist/cc0-library/opengameart"
KENNEY = ROOT / "dist/cc0-library"
NIGHT = ROOT / "dist/cc0-night"
OUT = WORLD / "Packages/net.wirenook.world/Sounds/recorded"
RATE = 44100

# name: (source, start seconds, length seconds or None for all, fade seconds, gain dB, extra filters)
LOOPS = {
    "fire": (LIBRARY / "fire.wav", 0.0, None, 1.5, 15.0, ""),
    "torch-a": (LIBRARY / "fire.wav", 2.0, 7.5, 1.0, 15.0, "highpass=f=250,"),
    "torch-b": (LIBRARY / "fire.wav", 10.5, 8.3, 1.0, 15.0, "highpass=f=250,"),
    "torch-c": (LIBRARY / "fire.wav", 19.5, 6.9, 1.0, 15.0, "highpass=f=250,"),
    "dungeon-air": (LIBRARY / "dungeon_ambient_1.ogg", 0.0, None, 2.0, 0.0, ""),
    "night-crickets": (NIGHT / "crickets_1.mp3", 0.2, 11.0, 1.0, 6.0, ""),
    # The same eleven seconds played slower and faster: other crickets, and loops of other lengths,
    # so that the three together take minutes to come round.
    "night-crickets-low": (NIGHT / "crickets_1.mp3", 0.2, 11.0, 1.5, 5.0, "asetrate=44100*0.93,aresample=44100,"),
    "night-crickets-high": (NIGHT / "crickets_1.mp3", 0.2, 11.0, 1.3, 4.0, "asetrate=44100*1.07,aresample=44100,"),
    # A check at work: a machine's murmur, raised a fifth; undoing, the same lowered.
    "advance": (KENNEY / "kenney-sci-fi-sounds/computerNoise_001.ogg", 0.5, 3.0, 0.5, -15.0, "asetrate=44100*1.5,aresample=44100,"),
    "regress": (KENNEY / "kenney-sci-fi-sounds/computerNoise_001.ogg", 0.5, 3.0, 0.5, -15.0, "asetrate=44100*0.67,aresample=44100,"),
    # The kiosk's hum, low and quiet.
    "kiosk-hum": (KENNEY / "kenney-sci-fi-sounds/computerNoise_000.ogg", 0.5, 4.0, 1.0, -14.0, "lowpass=f=900,"),
    # A patty on the grill: the burner's roar taken high and thin, and the fire's snaps.
    "sizzle": (KENNEY / "kenney-sci-fi-sounds/thrusterFire_000.ogg", 0.5, 4.0, 1.0, 8.0, "highpass=f=1800,"),
}

# One-shots: a stretch of a recording, its end faded out, no louder than the loops.
# name: (source, start seconds, length seconds, fade-out seconds, gain dB)
SHOTS = {
    "complete": (KENNEY / "kenney-interface-sounds/confirmation_002.ogg", 0.0, 0.54, 0.08, 0.0),
    "undone": (KENNEY / "kenney-interface-sounds/back_002.ogg", 0.0, 0.07, 0.02, 0.0),
    "knock": (KENNEY / "kenney-impact-sounds/impactPlank_medium_000.ogg", 0.0, 0.6, 0.15, 0.0),
}

# A loop laid out from short recordings: a well's drips, four drops at their own times in 3.2 s.
# name: (seconds, [(source, at seconds, gain dB)])
LAID = {
    "well-drips": (3.2, [
        (KENNEY / "kenney-interface-sounds/drop_001.ogg", 0.15, -10.0),
        (KENNEY / "kenney-interface-sounds/drop_003.ogg", 1.05, -13.0),
        (KENNEY / "kenney-interface-sounds/drop_002.ogg", 1.9, -11.0),
        (KENNEY / "kenney-interface-sounds/drop_004.ogg", 2.6, -15.0),
    ]),
}

MIRROR = "http://cc0.cor.home/packs/"


def fetch_missing():
    """The Kenney packs the loops above use, from the local CC0 mirror, where they are not yet on disk."""
    import urllib.request
    wanted = [source for source, *_ in LOOPS.values()] + [source for source, *_ in SHOTS.values()]
    wanted += [source for _, parts in LAID.values() for source, _, _ in parts]
    for source in wanted:
        if source.exists() or KENNEY not in source.parents or LIBRARY in source.parents:
            continue
        pack = source.parent.name
        source.parent.mkdir(parents=True, exist_ok=True)
        with urllib.request.urlopen(MIRROR + pack + "/Audio/" + source.name, timeout=60) as response:
            source.write_bytes(response.read())


def decode(path, start=0.0, length=None, filters=""):
    command = ["ffmpeg", "-v", "error", "-ss", str(start)]
    if length is not None:
        command += ["-t", str(length)]
    command += ["-i", str(path), "-ac", "1", "-ar", str(RATE)]
    if filters:
        command += ["-af", filters.rstrip(",")]
    command += ["-f", "f32le", "-"]
    raw = subprocess.run(command, check=True, capture_output=True).stdout
    return numpy.frombuffer(raw, dtype=numpy.float32).astype(numpy.float64)


def db(value):
    return 20.0 * numpy.log10(max(float(value), 1e-9))


def rms(samples):
    return float(numpy.sqrt(numpy.mean(samples * samples)))


def write(samples, target):
    subprocess.run(
        ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
         "-c:a", "libvorbis", "-q:a", "4", str(target)],
        input=samples.astype(numpy.float32).tobytes(), check=True)


fetch_missing()

for name, (source, start, length, fade, gain) in SHOTS.items():
    sound = decode(source, start, length) * (10.0 ** (gain / 20.0))
    count = min(len(sound), int(fade * RATE))
    sound[-count:] *= numpy.linspace(1.0, 0.0, count)
    peak = float(numpy.max(numpy.abs(sound)))
    if peak > 0.89:
        sound *= 0.89 / peak
    write(sound, OUT / (name + ".ogg"))
    print(f"shot `{name}.ogg`: {len(sound) / RATE:.2f} s, peak {db(numpy.max(numpy.abs(sound))):.1f} dB")

for name, (seconds, parts) in LAID.items():
    laid = numpy.zeros(int(seconds * RATE))
    for source, at, gain in parts:
        drop = decode(source) * (10.0 ** (gain / 20.0))
        first = int(at * RATE)
        end = min(len(laid), first + len(drop))
        laid[first:end] += drop[:end - first]
    write(laid, OUT / (name + ".ogg"))
    print(f"laid `{name}.ogg`: {seconds:.1f} s, level {db(rms(laid)):.1f} dB")

rows = []
for name, (source, start, length, fade, gain, filters) in LOOPS.items():
    sound = decode(source, start, length, filters) * (10.0 ** (gain / 20.0))
    count = int(fade * RATE)
    # Equal-power fade of the tail into the head; what is written starts after the head.
    ramp = numpy.linspace(0.0, 1.0, count)
    head, body, tail = sound[:count], sound[count:-count], sound[-count:]
    joined = numpy.concatenate([body, tail * numpy.cos(ramp * numpy.pi / 2) + head * numpy.sin(ramp * numpy.pi / 2)])
    peak = float(numpy.max(numpy.abs(joined)))
    if peak > 0.89:
        joined *= 0.89 / peak

    target = OUT / (name + ".ogg")
    write(joined, target)

    # Measured on what was written, decoded again.
    written = decode(target)
    window = int(0.05 * RATE)
    level = rms(written)
    steps = numpy.abs(numpy.diff(written))
    across = abs(written[0] - written[-1])
    rows.append((
        name, len(written) / RATE, db(level), db(numpy.max(numpy.abs(written))),
        db(rms(written[-window:])) - db(level), db(rms(written[:window])) - db(level),
        across / max(float(numpy.percentile(steps, 99)), 1e-9),
    ))

print("| Loop | Seconds | Level dB | Peak dB | Last 50 ms | First 50 ms | Step across the seam |")
print("| --- | --- | --- | --- | --- | --- | --- |")
for name, seconds, level, peak, last, first, step in rows:
    print(f"| `{name}.ogg` | {seconds:.1f} | {level:.1f} | {peak:.1f} | {last:+.1f} dB | {first:+.1f} dB | {step:.2f} of a loud step |")
sys.exit(0)
