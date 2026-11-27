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
}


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
    subprocess.run(
        ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
         "-c:a", "libvorbis", "-q:a", "4", str(target)],
        input=joined.astype(numpy.float32).tobytes(), check=True)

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
