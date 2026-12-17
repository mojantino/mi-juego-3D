"""Rebuild the six reusable crag meshes used by the Valley M03/M04 escarpment.

Run from the repository root with Blender 5.3:

    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b ^
        --factory-startup --python-exit-code 1 --python tools/sculpt-crags.py

The first M03 generator lathed a handful of rounded discs around a centre, so the
cliff read as a pile of boulders. This generator uses a small number of irregular
bedding layers and, importantly, breaks the bed edges into sectors: only part of
a circumference steps in or out, while other parts keep descending as one wall.
That produces partial ledges and overhangs instead of continuous layer-cake
discs. Walls, ledges and caps own separate vertices so Unity's auto normals stay
crisp on joints while the vertical faces remain smoothly carved. Deterministic
seeds keep the scene layout reproducible.

A crag is Y-up: x/z are horizontal, y is vertical. Outcrop() in Gneiss.cs scales
these units by the requested radius/height, so keeping the old envelope
(radius ~1, y from -0.9 to 1.1) preserves the existing cliff layout.
Outputs: Open Empires/Assets/Valley/M03/Gneiss0..5.obj and art/m04/crags/Gneiss.blend.
"""

from math import cos, sin, tau
from pathlib import Path
import random

import bpy

ROOT = Path(__file__).resolve().parents[1]
EXPORT = ROOT / "Open Empires" / "Assets" / "Valley" / "M03"
ART = ROOT / "art" / "m04" / "crags"
ART.mkdir(parents=True, exist_ok=True)


# t is the normalised boundary height; profile is the base radius at each boundary.
# steps is the maximum fractional bed step, full is the chance of a full-ring bed.
# grooves are (side-index, depth, first-boundary, last-boundary).
SPECS = [
    dict(seed=9843, y0=-0.88, y1=1.06, sides=13, ax=1.00, az=0.86, ribs=0.075,
         steps=0.12, full=0.15, lean=(0.10, 0.05), twist=0.022, warp=0.040,
         t=[0.0, 0.15, 0.35, 0.56, 0.74, 0.89, 1.0],
         profile=[1.04, 1.00, 1.05, 0.96, 1.01, 0.89, 0.76],
         grooves=[(3, 0.18, 1, 5)], top_rise=0.040),
    dict(seed=9844, y0=-0.88, y1=1.03, sides=12, ax=1.00, az=0.88, ribs=0.085,
         steps=0.13, full=0.20, lean=(0.06, 0.10), twist=0.020, warp=0.045,
         t=[0.0, 0.14, 0.31, 0.50, 0.69, 0.85, 1.0],
         profile=[1.05, 0.98, 1.02, 0.93, 0.98, 0.86, 0.68],
         grooves=[(8, 0.18, 2, 5)], top_rise=0.035),
    dict(seed=9845, y0=-0.90, y1=1.14, sides=11, ax=0.94, az=0.84, ribs=0.090,
         steps=0.12, full=0.15, lean=(0.14, 0.05), twist=0.026, warp=0.038,
         t=[0.0, 0.12, 0.27, 0.44, 0.61, 0.78, 0.92, 1.0],
         profile=[0.94, 0.90, 0.95, 0.87, 0.90, 0.78, 0.64, 0.45],
         grooves=[(2, 0.20, 1, 6)], top_rise=0.050),
    dict(seed=9846, y0=-0.85, y1=1.02, sides=11, ax=1.04, az=0.92, ribs=0.100,
         steps=0.14, full=0.20, lean=(0.08, 0.12), twist=0.026, warp=0.040,
         t=[0.0, 0.16, 0.37, 0.58, 0.77, 0.91, 1.0],
         profile=[1.05, 1.08, 0.99, 1.02, 0.93, 0.86, 0.64],
         grooves=[(4, 0.20, 1, 4)], top_rise=0.030),
    dict(seed=9847, y0=-0.80, y1=0.96, sides=13, ax=1.00, az=0.95, ribs=0.050,
         steps=0.035, full=0.0, lean=(0.05, 0.05), twist=0.012, warp=0.030,
         t=[0.0, 0.18, 0.41, 0.63, 0.82, 1.0],
         profile=[0.97, 1.01, 0.96, 0.89, 0.78, 0.58],
         grooves=[], top_rise=0.020),
    dict(seed=9848, y0=-0.86, y1=1.05, sides=14, ax=0.97, az=0.82, ribs=0.090,
         steps=0.15, full=0.10, lean=(0.12, 0.08), twist=0.028, warp=0.045,
         t=[0.0, 0.15, 0.33, 0.52, 0.70, 0.86, 1.0],
         profile=[1.00, 0.95, 1.04, 0.91, 1.00, 0.86, 0.65],
         grooves=[(7, 0.18, 1, 5)], top_rise=0.040),
]


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def make_crag(spec):
    rng = random.Random(spec["seed"])
    layers = len(spec["t"]) - 1
    sides = spec["sides"]
    base_angles = [(j + rng.uniform(-0.14, 0.14)) * tau / sides for j in range(sides)]
    phase = [rng.uniform(0.0, tau) for _ in range(6)]
    lean_x, lean_z = spec["lean"]

    # Per-boundary ring data. radii_top is where the layer below ends; radii_base
    # is the neutral ring. The upper layer may step in/out from it per sector.
    rings = []
    for b in range(layers + 1):
        t = b / layers
        cx = lean_x * (t ** 1.25) + 0.012 * sin(t * 5.3 + phase[0])
        cz = lean_z * (t ** 1.25) + 0.012 * sin(t * 4.1 + phase[1])
        y = spec["y0"] + (spec["y1"] - spec["y0"]) * spec["t"][b]
        angles = [base_angles[j] + spec["twist"] * sin(t * 3.7 + j * 0.37) for j in range(sides)]
        radii = []
        y_offsets = []
        for j, a in enumerate(angles):
            r = spec["profile"][b] * (1.0 + spec["ribs"] * (
                0.48 * sin(2.0 * a + phase[2])
                + 0.30 * sin(3.0 * a + phase[3] + t * 1.4)
                + 0.22 * sin(5.0 * a + phase[4] - t * 2.1)
                + 0.48 * rng.uniform(-1.0, 1.0)
            ))
            for groove_side, depth, first, last in spec["grooves"]:
                if first <= b <= last:
                    fade = smoothstep(first - 0.6, first + 0.4, b) * (1.0 - smoothstep(last - 0.4, last + 0.8, b))
                    for offset, weight in ((0, 1.0), (-1, 0.42), (1, 0.42)):
                        if (j - groove_side - offset) % sides == 0:
                            r *= 1.0 - depth * weight * fade
            radii.append(r)
            y_offsets.append(spec["warp"] * (
                0.55 * sin(2.0 * a + phase[1] + b * 0.67)
                + 0.30 * sin(4.0 * a + phase[3] - b * 0.42)
                + 0.35 * rng.uniform(-1.0, 1.0)
            ))
        rings.append(dict(cx=cx, cz=cz, y=y, angles=angles, radii=radii, y_offsets=y_offsets))

    # Build partial bed steps at internal boundaries. Only some contiguous
    # sectors step; the rest of the circumference continues as one wall.
    top_radii = [list(r["radii"]) for r in rings]
    bottom_radii = [list(r["radii"]) for r in rings]
    for b in range(layers + 1):
        if b == 0:
            continue
        delta = [0.0] * sides
        sectors = rng.randint(1, 2)
        for _ in range(sectors):
            length = rng.randint(max(1, sides // 6), max(2, sides // 2))
            start = rng.randrange(sides)
            amount = rng.uniform(-0.72, 0.95) * spec["steps"]
            for k in range(length):
                delta[(start + k) % sides] += amount
        if spec["full"] > 0.0 and rng.random() < spec["full"]:
            amount = rng.uniform(-0.55, 0.75) * spec["steps"]
            for j in range(sides):
                delta[j] += amount
        for j in range(sides):
            delta[j] = max(-0.22, min(0.22, delta[j]))
            bottom_radii[b][j] = top_radii[b][j] * (1.0 + delta[j])

    verts = []
    faces = []

    def point(boundary, radii, j):
        r = rings[boundary]
        return (
            r["cx"] + cos(r["angles"][j]) * radii[j] * spec["ax"],
            r["y"] + r["y_offsets"][j],
            r["cz"] + sin(r["angles"][j]) * radii[j] * spec["az"],
        )

    def add_ring(boundary, radii):
        ids = []
        for j in range(sides):
            ids.append(len(verts))
            verts.append(point(boundary, radii, j))
        return ids

    def quad(a, b, c, d):
        faces.append((a, b, c))
        faces.append((a, c, d))

    # Walls: layer i runs from its bottom radius at boundary i to the lower
    # layer's top radius at boundary i+1.
    for i in range(layers):
        bottom = add_ring(i, bottom_radii[i])
        top = add_ring(i + 1, top_radii[i + 1])
        for j in range(sides):
            k = (j + 1) % sides
            quad(bottom[j], top[j], top[k], bottom[k])

    # Partial ledges / overhangs. Where the upper bed steps outward (U > L) the
    # annular face points down; where it steps inward (U < L) it points up.
    for b in range(1, layers):
        lower = top_radii[b]
        upper = bottom_radii[b]
        if all(abs(upper[j] - lower[j]) < 0.012 for j in range(sides)):
            continue
        lower_ids = add_ring(b, lower)
        upper_ids = add_ring(b, upper)
        for j in range(sides):
            k = (j + 1) % sides
            if abs(upper[j] - lower[j]) < 0.012 and abs(upper[k] - lower[k]) < 0.012:
                continue
            if upper[j] + upper[k] >= lower[j] + lower[k]:
                # The upper bed protrudes: the exposed annular face looks down.
                quad(upper_ids[j], upper_ids[k], lower_ids[k], lower_ids[j])
            else:
                # The upper bed recedes: the exposed annular face is a ledge top.
                quad(lower_ids[j], upper_ids[j], upper_ids[k], lower_ids[k])

    # Caps.
    bottom = add_ring(0, bottom_radii[0])
    bottom_ring = rings[0]
    bottom_center = len(verts)
    verts.append((bottom_ring["cx"], min(bottom_ring["y"] + w for w in bottom_ring["y_offsets"]) - 0.01,
                  bottom_ring["cz"]))
    for j in range(sides):
        k = (j + 1) % sides
        faces.append((bottom[k], bottom_center, bottom[j]))

    top = add_ring(layers, top_radii[layers])
    top_ring = rings[layers]
    top_center = len(verts)
    verts.append((top_ring["cx"] + 0.02 * sin(phase[2]),
                  max(top_ring["y"] + w for w in top_ring["y_offsets"]) + spec["top_rise"],
                  top_ring["cz"]))
    for j in range(sides):
        k = (j + 1) % sides
        faces.append((top[j], top_center, top[k]))

    return verts, faces


def export_obj(variant, verts, faces):
    path = EXPORT / f"Gneiss{variant}.obj"
    with path.open("w", encoding="ascii", newline="\n") as out:
        out.write(f"o Gneiss{variant}\ns 1\n")
        for x, y, z in verts:
            out.write(f"v {x:.5f} {y:.5f} {z:.5f}\n")
        for a, b, c in faces:
            out.write(f"f {a + 1} {b + 1} {c + 1}\n")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for variant, spec in enumerate(SPECS):
        verts, faces = make_crag(spec)
        export_obj(variant, verts, faces)
        mesh = bpy.data.meshes.new(f"Gneiss{variant}")
        mesh.from_pydata([(x, -z, y) for x, y, z in verts], [], faces)
        mesh.update()
        obj = bpy.data.objects.new(f"Gneiss{variant}", mesh)
        bpy.context.collection.objects.link(obj)
        obj.location = ((variant % 3 - 1) * 3.2, (variant // 3) * 3.2, 0.0)
        print(f"Gneiss{variant}: {len(verts)} verts, {len(faces)} tris")
    bpy.ops.wm.save_as_mainfile(filepath=str(ART / "Gneiss.blend"))


if __name__ == "__main__":
    main()
