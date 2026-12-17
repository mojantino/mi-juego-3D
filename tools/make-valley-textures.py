"""Procedural tileable detail textures for the Valley M04 art pass.

Run with a Python that has numpy and Pillow (the bundled workspace runtime does):

    <python> tools/make-valley-textures.py

Outputs grayscale/colour maps under art/m04/textures. Chosen files are copied to
Open Empires/Assets/Valley/Resources/Valley/ and sampled by Vale.shader.
"""

from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "art" / "m04" / "textures"
OUT.mkdir(parents=True, exist_ok=True)


def periodic_noise(size, seed, beta=2.0, ax=1.0, ay=1.0):
    """Periodic 1/f^beta noise; larger ay stretches features vertically."""
    rng = np.random.default_rng(seed)
    white = rng.normal(size=(size, size))
    spectrum = np.fft.fft2(white)
    fy = np.fft.fftfreq(size)[:, None]
    fx = np.fft.fftfreq(size)[None, :]
    k = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2)
    k[0, 0] = 1.0
    spectrum *= 1.0 / np.power(k, beta)
    spectrum[0, 0] = 0.0
    out = np.fft.ifft2(spectrum).real
    out -= out.mean()
    std = out.std()
    return out / (std if std > 1e-9 else 1.0)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def save_gray(name, values):
    values = np.clip(values, 0.0, 1.0)
    rgb = np.stack([values, values, values], axis=-1)
    Image.fromarray((rgb * 255.0 + 0.5).astype(np.uint8), "RGB").save(OUT / name)


def save_rgba(name, rgb, alpha=None, preview=None):
    rgb = np.clip(rgb, 0.0, 1.0)
    if alpha is None:
        alpha = np.ones(rgb.shape[:2], dtype=np.float32)
    alpha = np.clip(alpha, 0.0, 1.0)
    rgbe = np.stack([rgb[..., 0], rgb[..., 1], rgb[..., 2], alpha], axis=-1)
    Image.fromarray((rgbe * 255.0 + 0.5).astype(np.uint8), "RGBA").save(OUT / name)
    if preview:
        Image.fromarray((rgb * 255.0 + 0.5).astype(np.uint8), "RGB").save(OUT / preview, quality=94)


def save_rgb(name, rgb, preview=None):
    save_rgba(name, rgb, None, preview)


def periodic_voronoi(size, nx, ny, seed, warp=0.018):
    """Tileable jittered Voronoi fields, returned as (F1, F2, cell id)."""
    rng = np.random.default_rng(seed)
    gy, gx = np.mgrid[0:ny, 0:nx]
    cx = (gx + rng.random((ny, nx))) / nx
    cy = (gy + rng.random((ny, nx))) / ny
    centers = np.stack([cx.ravel(), cy.ravel()], axis=1)
    yy, xx = np.mgrid[0:size, 0:size] / float(size)
    wx = periodic_noise(size, seed + 11, beta=2.0, ax=1.0, ay=1.8)
    wy = periodic_noise(size, seed + 12, beta=2.0, ax=1.8, ay=1.0)
    xx = (xx + warp * wx) % 1.0
    yy = (yy + warp * wy) % 1.0
    first = np.full((size, size), 10.0, dtype=np.float32)
    second = np.full((size, size), 10.0, dtype=np.float32)
    cell = np.zeros((size, size), dtype=np.int32)
    for index, (px, py) in enumerate(centers):
        dx = (xx - px + 0.5) % 1.0 - 0.5
        dy = (yy - py + 0.5) % 1.0 - 0.5
        distance = np.sqrt(dx * dx + dy * dy)
        closer = distance < first
        second = np.where(closer, first, np.minimum(second, distance))
        cell = np.where(closer, index, cell)
        first = np.where(closer, distance, first)
    return first, second, cell


def bark():
    n = 512
    yy, xx = np.mgrid[0:n, 0:n] / float(n)
    warp = periodic_noise(n, 91, beta=2.0, ax=1.0, ay=2.4)
    vertical_noise = periodic_noise(n, 92, beta=1.6, ax=0.5, ay=3.0)
    plate = periodic_noise(n, 93, beta=1.5, ax=1.0, ay=2.8)
    fine = periodic_noise(n, 94, beta=0.9, ax=1.0, ay=4.0)

    # Vertical fissures: periodic phase in x, broken/warped by noise.
    phase = xx + 0.032 * warp + 0.012 * vertical_noise
    crack1 = np.abs(np.sin(np.pi * (7.0 * phase + 0.11 * vertical_noise)))
    crack2 = np.abs(np.sin(np.pi * (13.0 * phase + 0.07 * warp + 0.22)))
    fissure = np.minimum(crack1, 0.58 + 0.65 * crack2)

    plate_light = 0.56 + 0.16 * np.tanh(plate) + 0.10 * np.tanh(vertical_noise)
    value = plate_light * (0.64 + 0.36 * smoothstep(0.04, 0.42, fissure))
    # Raised ridges catch a little light; deep cracks stay dark.
    value += 0.12 * smoothstep(0.55, 0.92, fissure) * (0.7 + 0.3 * fine)
    value -= 0.10 * smoothstep(0.12, 0.0, fissure)
    value += 0.055 * fine
    value = np.clip(value, 0.06, 0.97)

    # Warm, low-saturation bark that works under the species trunk tint.
    r = value * 1.06
    g = value * 0.90
    b = value * 0.77
    rgb = np.stack([r, g, b], axis=-1)
    rgb = np.clip(rgb, 0.0, 1.0)
    Image.fromarray((rgb * 255.0 + 0.5).astype(np.uint8), "RGB").save(OUT / "Bark.png")


def moss():
    n = 512
    big = periodic_noise(n, 1201, beta=2.3, ax=1.0, ay=1.0)
    med = periodic_noise(n, 1202, beta=1.6, ax=1.2, ay=1.0)
    fine = periodic_noise(n, 1203, beta=0.9, ax=1.0, ay=1.3)
    height = 0.52 + 0.22 * np.tanh(big) + 0.14 * np.tanh(med) + 0.08 * np.tanh(fine)
    dx = np.roll(height, -1, 1) - np.roll(height, 1, 1)
    dy = np.roll(height, -1, 0) - np.roll(height, 1, 0)
    shade = np.clip(0.86 + (dx * 0.8 + dy * 0.55) * 4.2, 0.45, 1.18)
    t = smoothstep(0.28, 0.72, height)
    dark = np.array([0.07, 0.11, 0.035])
    mid = np.array([0.20, 0.30, 0.08])
    light = np.array([0.39, 0.51, 0.16])
    low = dark + (mid - dark) * (t * 2.0)[..., None]
    high = mid + (light - mid) * ((t - 0.5) * 2.0)[..., None]
    rgb = np.where(t[..., None] < 0.5, low, high)
    dry_mask = smoothstep(0.15, 0.55, periodic_noise(n, 1204, beta=2.0, ax=1.0, ay=1.4))
    dry_mask *= smoothstep(0.55, 0.85, periodic_noise(n, 1205, beta=1.1, ax=1.0, ay=1.0))
    dry = np.array([0.47, 0.42, 0.20])
    rgb = rgb * (1.0 - 0.45 * dry_mask[..., None]) + dry * 0.45 * dry_mask[..., None]
    rgb *= shade[..., None]
    speck = smoothstep(0.72, 0.95, periodic_noise(n, 1206, beta=0.3, ax=1.0, ay=1.0))
    rgb += speck[..., None] * np.array([0.10, 0.10, 0.03])
    save_rgba("Moss.png", rgb, None, "Moss-preview.jpg")


def rock_detail():
    n = 512
    a = periodic_noise(n, 1301, beta=1.7, ax=1.0, ay=1.0)
    b = periodic_noise(n, 1302, beta=1.1, ax=1.0, ay=1.0)
    c = periodic_noise(n, 1303, beta=0.8, ax=1.0, ay=1.0)
    d = periodic_noise(n, 1304, beta=2.0, ax=1.0, ay=1.4)
    field_a = a * 0.70 + b * 0.30
    field_b = b * 0.65 - a * 0.35
    crack_a = 1.0 - smoothstep(0.02, 0.10, np.abs(field_a))
    crack_b = 1.0 - smoothstep(0.015, 0.075, np.abs(field_b))
    crack = np.clip(crack_a + 0.55 * crack_b, 0.0, 1.0)
    height = 0.55 + 0.20 * np.tanh(a) + 0.12 * np.tanh(b) + 0.05 * np.tanh(c) + 0.06 * np.tanh(d) - 0.28 * crack
    cavity = smoothstep(0.25, 0.72, height + 0.08)
    value = 0.62 + 0.22 * np.tanh(a) + 0.12 * np.tanh(b) + 0.09 * c - 0.35 * crack
    value += 0.035 * periodic_noise(n, 1305, beta=0.35, ax=1.0, ay=1.6)
    value = np.clip(value, 0.08, 0.97)
    rgb = np.stack([value * 1.03, value * 0.98, value * 0.90], axis=-1)
    rgb *= (1.0 - 0.22 * crack[..., None])
    save_rgba("RockDetail.png", rgb, cavity, "RockDetail-preview.jpg")


def cobble():
    n = 512
    first, second, cell = periodic_voronoi(n, 7, 6, 1401, warp=0.020)
    edge = second - first
    stone = smoothstep(0.0025, 0.035, edge)
    fine = periodic_noise(n, 1402, beta=1.0, ax=1.4, ay=1.0)
    medium = periodic_noise(n, 1403, beta=1.8, ax=1.0, ay=1.0)
    palette = np.array([
        [0.60, 0.55, 0.46], [0.66, 0.60, 0.51], [0.52, 0.48, 0.39],
        [0.47, 0.42, 0.34], [0.58, 0.52, 0.42], [0.63, 0.56, 0.45],
    ])
    rgb = palette[cell % len(palette)].copy()
    rgb *= (0.76 + 0.36 * stone + 0.06 * medium)[..., None]
    rgb *= (0.92 + 0.14 * fine)[..., None]
    joint = 1.0 - smoothstep(0.002, 0.028, edge)
    joint_macro = smoothstep(-0.15, 0.45, periodic_noise(n, 1404, beta=1.8, ax=1.0, ay=1.0))
    dirt = np.array([0.22, 0.18, 0.13])
    moss = np.array([0.18, 0.26, 0.09])
    joint_color = dirt + (moss - dirt) * joint_macro[..., None]
    rgb = rgb * (1.0 - joint[..., None]) + joint_color * joint[..., None]
    height = stone * (0.82 + 0.18 * smoothstep(0.0, 0.3, fine + 0.5))
    save_rgba("Cobble.png", rgb, height, "Cobble-preview.jpg")


def rock_normal():
    """Tileable rock normal map (stored linear; see ValleyTextureImport.cs)."""
    n = 512
    a = periodic_noise(n, 1501, beta=1.8, ax=1.0, ay=1.0)
    b = periodic_noise(n, 1502, beta=1.1, ax=1.2, ay=1.0)
    c = periodic_noise(n, 1503, beta=0.6, ax=1.0, ay=1.2)
    field_a = a * 0.70 + b * 0.30
    field_b = b * 0.65 - a * 0.35
    crack_a = 1.0 - smoothstep(0.02, 0.10, np.abs(field_a))
    crack_b = 1.0 - smoothstep(0.015, 0.075, np.abs(field_b))
    crack = np.clip(crack_a + 0.55 * crack_b, 0.0, 1.0)
    height = 0.55 + 0.22 * np.tanh(a) + 0.12 * np.tanh(b) + 0.05 * np.tanh(c) - 0.30 * crack
    dx = np.roll(height, -1, 1) - np.roll(height, 1, 1)
    dy = np.roll(height, -1, 0) - np.roll(height, 1, 0)
    strength = 2.8
    nx = -dx * strength
    ny = -dy * strength
    nz = np.ones_like(nx)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([0.5 + 0.5 * nx / length, 0.5 + 0.5 * ny / length, 0.5 + 0.5 * nz / length], axis=-1)
    save_rgb("RockNormal.png", rgb, "RockNormal-preview.jpg")


if __name__ == "__main__":
    bark()
    moss()
    rock_detail()
    rock_normal()
    cobble()
    print("VALLEY TEXTURES DONE ->", OUT)
