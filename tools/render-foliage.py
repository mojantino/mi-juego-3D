r"""Render reproducible foliage card textures with Blender 5.3 (Eevee, emission).

Run from the repository root with Unity/other GPU editors closed:

    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup ^
        --python-exit-code 1 --python tools/render-foliage.py

Outputs 1024px RGBA PNGs under art/m04/foliage. The chosen files are copied to
Open Empires/Assets/Valley/Resources/Valley/ and consumed by Canopy.cs / Meadow.cs.
Geometry is rendered flat (emission + vertex color) so the runtime texture carries
organic silhouettes and baked value variation without a world-space light direction.
"""

import math
import random
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "art" / "m04" / "foliage"
OUT.mkdir(parents=True, exist_ok=True)


class Builder:
    def __init__(self):
        self.vertices = []
        self.colors = []
        self.faces = []

    def vertex(self, x, y, z, color):
        self.vertices.append((x, y, z))
        self.colors.append((color[0], color[1], color[2], 1.0))
        return len(self.vertices) - 1

    def face(self, a, b, c):
        self.faces.append((a, b, c))

    def quad(self, a, b, c, d):
        self.face(a, b, c)
        self.face(a, c, d)

    def ribbon(self, points, widths, color0, color1, depth):
        """Tapered 2D branch ribbon; points are (x, z)."""
        count = len(points)
        left = []
        right = []
        for i, (x, z) in enumerate(points):
            if i == 0:
                dx, dz = points[1][0] - x, points[1][1] - z
            elif i == count - 1:
                dx, dz = x - points[i - 1][0], z - points[i - 1][1]
            else:
                dx, dz = points[i + 1][0] - points[i - 1][0], points[i + 1][1] - points[i - 1][1]
            length = math.hypot(dx, dz) or 1.0
            nx, nz = -dz / length, dx / length
            w = widths[i] if isinstance(widths, (list, tuple)) else widths
            t = i / max(1, count - 1)
            c = tuple(color0[k] + (color1[k] - color0[k]) * t for k in range(3))
            left.append(self.vertex(x + nx * w, depth, z + nz * w, c))
            right.append(self.vertex(x - nx * w, depth, z - nz * w, c))
        for i in range(count - 1):
            self.quad(left[i], right[i], right[i + 1], left[i + 1])

    def leaf(self, base, angle, length, width, lum, depth, curve=0.15, warmth=0.0, flat_base=0.72):
        """Lanceolate leaf with a midrib-like bend and value gradient."""
        dx, dz = math.cos(angle), math.sin(angle)
        nx, nz = -dz, dx
        stations = (0.14, 0.34, 0.56, 0.77, 0.92)
        base_color = leaf_color(lum * flat_base, warmth)
        previous_l = None
        previous_r = None
        base_index = self.vertex(base[0], depth, base[1], base_color)
        for s in stations:
            w = width * (math.sin(math.pi * s) ** 0.68) * (0.86 + 0.14 * math.sin(s * math.pi * 2.0 + 0.4))
            bend = curve * length * (s * s - 0.35 * s)
            cx = base[0] + dx * length * s + nx * bend
            cz = base[1] + dz * length * s + nz * bend
            lt = min(1.0, lum * (0.78 + 0.28 * s))
            c = leaf_color(lt, warmth)
            li = self.vertex(cx + nx * w, depth, cz + nz * w, c)
            ri = self.vertex(cx - nx * w, depth, cz - nz * w, c)
            if previous_l is None:
                self.face(base_index, li, ri)
            else:
                self.quad(previous_l, previous_r, ri, li)
            previous_l, previous_r = li, ri
        tip_c = leaf_color(min(1.0, lum * 1.08), warmth)
        tip = self.vertex(base[0] + dx * length, depth, base[1] + dz * length, tip_c)
        if previous_l is not None:
            self.face(previous_l, previous_r, tip)

    def build(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        attribute = mesh.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='CORNER')
        for loop in mesh.loops:
            attribute.data[loop.index].color = self.colors[loop.vertex_index]
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def leaf_color(lum, warmth=0.0):
    """Neutral/warm foliage value; Unity tints it with the species vertex color."""
    lum = max(0.0, min(1.25, lum))
    return (
        lum * (1.0 + 0.055 * warmth),
        lum * (1.0 + 0.018 * warmth),
        lum * (1.0 - 0.10 * warmth),
    )


def make_scene(name, size=1024, samples=48):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.image_settings.color_depth = '8'
    scene.render.image_settings.compression = 70
    scene.render.filepath = str(OUT / (name + ".png"))
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0
    scene.eevee.taa_render_samples = samples
    camera_data = bpy.data.cameras.new("CardCamera")
    camera_data.type = 'ORTHO'
    camera_data.ortho_scale = 1.0
    camera_data.clip_start = 0.01
    camera_data.clip_end = 100.0
    camera = bpy.data.objects.new("CardCamera", camera_data)
    scene.collection.objects.link(camera)
    camera.location = (0.0, -2.0, 0.0)
    camera.rotation_euler = (math.pi / 2.0, 0.0, 0.0)
    scene.camera = camera
    return scene


def emission_material():
    material = bpy.data.materials.new("FoliageEmission")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    for node in list(nodes):
        nodes.remove(node)
    out = nodes.new("ShaderNodeOutputMaterial")
    attr = nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1.0
    links.new(attr.outputs["Color"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], out.inputs["Surface"])
    return material


def finish(builder, name):
    scene = make_scene(name)
    obj = builder.build(name)
    obj.data.materials.append(emission_material())
    bpy.ops.render.render(write_still=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    for material in list(bpy.data.materials):
        bpy.data.materials.remove(material)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)


BROWN = (0.185, 0.118, 0.072)
BROWN_TIP = (0.30, 0.205, 0.125)


def broadleaf():
    rng = random.Random(2718)
    b = Builder()
    depth_back = 0.12
    # Main upright stem with slight S-curve.
    main_pts = []
    for k in range(9):
        t = k / 8.0
        main_pts.append((0.018 * math.sin(t * 3.0) + 0.006 * math.sin(t * 7.3), -0.47 + t * 0.86))
    b.ribbon(main_pts, [0.014 * (1 - i / 8.0) ** 0.75 + 0.0025 for i in range(9)], BROWN, BROWN_TIP, depth_back)

    def point_on(points, t):
        f = t * (len(points) - 1)
        i = min(len(points) - 2, int(f))
        k = f - i
        return (points[i][0] + (points[i + 1][0] - points[i][0]) * k,
                points[i][1] + (points[i + 1][1] - points[i][1]) * k)

    # Darker background leaves fill the crown interior and show through the gaps.
    for j in range(150):
        a = rng.uniform(0.0, math.tau)
        r = math.sqrt(rng.random())
        x = math.cos(a) * 0.325 * r
        z = 0.115 + math.sin(a) * 0.335 * r
        length = rng.uniform(0.028, 0.052)
        b.leaf((x, z), rng.uniform(0.0, math.tau), length, length * rng.uniform(0.30, 0.46),
               rng.uniform(0.24, 0.52), rng.uniform(0.115, 0.155), rng.uniform(-0.2, 0.2), rng.uniform(-0.25, 0.25))

    branches = []
    # Primary branches alternate left/right; lower ones are longer, upper ones short.
    primary_count = 10
    for j in range(primary_count):
        t = 0.12 + 0.78 * (j + 0.35) / primary_count
        start = point_on(main_pts, t)
        side = -1 if j % 2 == 0 else 1
        spread = math.radians(rng.uniform(32.0, 72.0))
        angle = math.pi / 2.0 + side * spread
        length = rng.uniform(0.19, 0.36) * (1.0 - 0.45 * t) + 0.04
        curve = side * rng.uniform(-0.55, 0.35)
        points = []
        for k in range(6):
            u = k / 5.0
            a = angle + curve * u
            x = start[0] + math.cos(a) * length * u
            z = start[1] + math.sin(a) * length * u
            points.append((x, z))
        b.ribbon(points, [0.0085 * (1 - k / 5.0) ** 0.7 + 0.0015 for k in range(6)], BROWN, BROWN_TIP, depth_back - 0.01)
        branches.append(points)
        # Secondary twigs; some point upward/backward to fill the crown.
        for q in range(3):
            base_t = rng.uniform(0.24, 0.80)
            bp = point_on(points, base_t)
            d = math.atan2(points[-1][1] - points[0][1], points[-1][0] - points[0][0])
            sub_angle = d + rng.uniform(-0.95, 0.95) + (0.28 if q == 0 else -0.25)
            sub_len = length * rng.uniform(0.34, 0.60)
            sub_points = []
            for k in range(4):
                u = k / 3.0
                a = sub_angle + 0.25 * math.sin(u * 2.0 + q)
                sub_points.append((bp[0] + math.cos(a) * sub_len * u, bp[1] + math.sin(a) * sub_len * u))
            b.ribbon(sub_points, [0.0045 * (1 - k / 3.0) ** 0.7 + 0.001 for k in range(4)], BROWN, BROWN_TIP, depth_back - 0.02)
            branches.append(sub_points)

    # Leaves: attach them at intervals along every branch/twig, alternating sides.
    for points in branches:
        seg_length = sum(math.hypot(points[k + 1][0] - points[k][0], points[k + 1][1] - points[k][1]) for k in range(len(points) - 1))
        count = max(7, int(seg_length / 0.0165))
        for j in range(count):
            t = (j + 0.5) / count
            bp = point_on(points, min(0.98, 0.12 + 0.88 * t))
            tang = math.atan2(points[-1][1] - points[0][1], points[-1][0] - points[0][0])
            side_sign = 1 if j % 2 == 0 else -1
            angle = tang + side_sign * rng.uniform(0.35, 1.15) + rng.uniform(-0.15, 0.15)
            length = rng.uniform(0.033, 0.071) * (1.0 - 0.26 * max(0.0, t - 0.6))
            width = length * rng.uniform(0.33, 0.50)
            depth = rng.uniform(-0.16, 0.20)
            lum = rng.uniform(0.44, 0.99)
            if depth > 0.07:
                lum *= 0.67
            elif depth < -0.06:
                lum = min(1.0, lum * 1.04)
            b.leaf(bp, angle, length, width, lum, depth, rng.uniform(-0.24, 0.24), rng.uniform(-0.2, 0.5))
        # A few leaves at the very tip for a rounded silhouette.
        tip = points[-1]
        tang = math.atan2(points[-1][1] - points[-2][1], points[-1][0] - points[-2][0])
        for k in range(5):
            depth = rng.uniform(-0.10, 0.18)
            lum = rng.uniform(0.48, 0.99) * (0.7 if depth > 0.07 else 1.0)
            b.leaf((tip[0] - math.cos(tang) * rng.uniform(0.0, 0.025), tip[1] - math.sin(tang) * rng.uniform(0.0, 0.025)),
                   tang + rng.uniform(-1.25, 1.25), rng.uniform(0.030, 0.061), rng.uniform(0.012, 0.026),
                   lum, depth, rng.uniform(-0.25, 0.25), rng.uniform(-0.1, 0.45))

    # Leaves along the upper main stem to close the central gap.
    for j in range(36):
        t = rng.uniform(0.10, 0.95)
        bp = point_on(main_pts, t)
        angle = math.pi / 2.0 + rng.uniform(-1.35, 1.35)
        length = rng.uniform(0.030, 0.065)
        depth = rng.uniform(-0.13, 0.17)
        lum = rng.uniform(0.45, 0.99) * (0.70 if depth > 0.07 else 1.0)
        b.leaf(bp, angle, length, length * rng.uniform(0.33, 0.48), lum, depth, rng.uniform(-0.25, 0.25), rng.uniform(-0.2, 0.35))
    finish(b, "CanopyBroadleaf")


def needle_bough(name, seed, kind):
    rng = random.Random(seed)
    b = Builder()
    depth_back = 0.13
    fir = kind == "fir"
    main_pts = []
    for k in range(10):
        t = k / 9.0
        x = (0.012 if fir else 0.02) * math.sin(t * 2.7 + 0.4) + (0.006 if fir else 0.018) * math.sin(t * 5.7)
        main_pts.append((x, -0.485 + t * 0.90))
    b.ribbon(main_pts, [0.012 * (1 - i / 9.0) ** 0.8 + 0.002 for i in range(10)], BROWN, BROWN_TIP, depth_back)

    def point_on(points, t):
        f = t * (len(points) - 1)
        i = min(len(points) - 2, int(f))
        k = f - i
        return (points[i][0] + (points[i + 1][0] - points[i][0]) * k,
                points[i][1] + (points[i + 1][1] - points[i][1]) * k)

    def needle(base, angle, length, width, lum, depth):
        b.leaf(base, angle, length, width, lum, depth, curve=rng.uniform(-0.17, 0.17), warmth=rng.uniform(-0.15, 0.30), flat_base=0.62)

    def twig(start, angle, length, width_scale, n_segments, depth):
        points = []
        for k in range(n_segments + 1):
            u = k / n_segments
            a = angle + math.sin(u * 2.0 + start[0] * 17.0) * (0.10 if fir else 0.16)
            points.append((start[0] + math.cos(a) * length * u, start[1] + math.sin(a) * length * u))
        b.ribbon(points, [0.0062 * width_scale * (1 - k / n_segments) ** 0.75 + 0.0012 for k in range(n_segments + 1)], BROWN, BROWN_TIP, depth)
        return points

    twig_list = []
    count = 17 if fir else 11
    for j in range(count):
        t = 0.10 + 0.82 * (j + 0.4) / count
        start = point_on(main_pts, t)
        side = -1 if j % 2 == 0 else 1
        # Fir boughs sweep outward and slightly downward; pine twigs are more open/upward.
        if fir:
            spread = math.radians(rng.uniform(58.0, 82.0))
            droop = rng.uniform(-0.12, 0.03)
        else:
            spread = math.radians(rng.uniform(44.0, 70.0))
            droop = rng.uniform(-0.20, -0.02)
        angle = math.pi / 2.0 + side * spread + droop
        profile = (0.34 + 0.66 * math.sin(min(1.0, t * 1.25) * math.pi * 0.78)) if fir else (0.45 + 0.55 * math.sin(t * math.pi))
        length = (rng.uniform(0.178, 0.265) if fir else rng.uniform(0.160, 0.255)) * profile
        length = max(0.055, length)
        segs = 5 if fir else 4
        points = twig(start, angle, length, 1.0 if fir else 0.85, segs, depth_back - 0.01)
        twig_list.append((points, fir))
        # One or two short secondary twigs per bough.
        if fir and t < 0.82:
            for q in range(2):
                bp = point_on(points, rng.uniform(0.25, 0.68))
                sub_angle = angle + side * rng.uniform(-0.62, 0.50) + (0.16 if q == 0 else -0.2)
                sub_points = twig(bp, sub_angle, length * rng.uniform(0.32, 0.55), 0.85, 3, depth_back - 0.02)
                twig_list.append((sub_points, fir))
        elif not fir and t < 0.72:
            bp = point_on(points, rng.uniform(0.42, 0.78))
            sub_angle = angle + side * rng.uniform(-0.55, 0.55)
            twig_list.append((twig(bp, sub_angle, length * rng.uniform(0.30, 0.50), 0.75, 3, depth_back - 0.018), fir))

    # Needles along main stem, twigs and sub-twigs.
    def needles_along(points, spacing, length_range, width_range, density_scale=1.0):
        seg_length = sum(math.hypot(points[k + 1][0] - points[k][0], points[k + 1][1] - points[k][1]) for k in range(len(points) - 1))
        count_n = max(3, int(seg_length / spacing * density_scale))
        for k in range(count_n):
            t = (k + rng.uniform(0.0, 0.82)) / count_n
            if t > 1.0:
                continue
            bp = point_on(points, t)
            tang = math.atan2(points[-1][1] - points[0][1], points[-1][0] - points[0][0])
            for side_sign in (-1, 1) if fir else (-1, 1):
                if not fir and rng.random() < 0.42:
                    continue
                angle = tang + side_sign * rng.uniform(0.50, 1.20) if fir else tang + rng.uniform(-1.55, 1.55)
                length = rng.uniform(*length_range)
                width = rng.uniform(*width_range)
                depth = rng.uniform(-0.11, 0.21)
                lit = rng.uniform(0.30, 0.97) * (0.82 + 0.22 * t)
                if depth > 0.08:
                    lit *= 0.67
                elif depth < -0.05:
                    lit = min(1.05, lit * 1.04)
                needle(bp, angle, length, width, lit, depth)

    if fir:
        for points, _ in twig_list:
            needles_along(points, 0.0090, (0.026, 0.052), (0.0030, 0.0056))
        needles_along(main_pts, 0.0118, (0.026, 0.046), (0.0028, 0.0050))
    else:
        for points, _ in twig_list:
            needles_along(points, 0.0150, (0.050, 0.092), (0.0040, 0.0074), 0.94)
        needles_along(main_pts, 0.0180, (0.048, 0.080), (0.0040, 0.0068))
        # Pine fascicles: long needles radiating from twig ends.
        for points, _ in twig_list:
            tip = points[-1]
            ptang = math.atan2(points[-1][1] - points[-2][1], points[-1][0] - points[-2][0])
            for k in range(9):
                ang = ptang + rng.uniform(-1.75, 1.75)
                needle((tip[0] + rng.uniform(-0.012, 0.012), tip[1] + rng.uniform(-0.012, 0.012)),
                       ang, rng.uniform(0.055, 0.098), rng.uniform(0.0040, 0.0072),
                       rng.uniform(0.50, 1.0), rng.uniform(-0.08, 0.17))
    # Dense leader tip.
    top = main_pts[-1]
    tang = math.atan2(main_pts[-1][1] - main_pts[-2][1], main_pts[-1][0] - main_pts[-2][0])
    for j in range(30 if fir else 22):
        ang = tang + rng.uniform(-1.25, 1.25)
        bp = (top[0] + rng.uniform(-0.012, 0.012), top[1] - rng.uniform(0.002, 0.085))
        needle(bp, ang, rng.uniform(0.030, 0.056) if fir else rng.uniform(0.052, 0.090),
               rng.uniform(0.0030, 0.0058) if fir else rng.uniform(0.0040, 0.0074),
               rng.uniform(0.45, 0.98), rng.uniform(-0.08, 0.18))
    finish(b, name)


def fern():
    rng = random.Random(5901)
    b = Builder()
    main_pts = []
    for k in range(9):
        t = k / 8.0
        main_pts.append((0.03 * math.sin(t * 2.1), -0.46 + t * 0.88))
    b.ribbon(main_pts, [0.010 * (1 - i / 8.0) ** 0.8 + 0.0013 for i in range(9)], (0.18, 0.21, 0.10), (0.28, 0.34, 0.15), 0.10)

    def point_on(points, t):
        f = t * (len(points) - 1)
        i = min(len(points) - 2, int(f))
        k = f - i
        return (points[i][0] + (points[i + 1][0] - points[i][0]) * k,
                points[i][1] + (points[i + 1][1] - points[i][1]) * k)

    pairs = 22
    for j in range(pairs):
        t = 0.08 + 0.88 * (j + 0.5) / pairs
        bp = point_on(main_pts, t)
        tang = math.pi / 2.0 + 0.14 * math.cos(t * 4.0)
        span = math.sin(math.pi * min(1.0, t * 1.10)) ** 0.62
        for side in (-1, 1):
            if rng.random() < 0.04 and t < 0.5:
                continue
            length = 0.045 + 0.24 * span * (1.0 - 0.20 * t) * rng.uniform(0.86, 1.0)
            pinna_angle = tang + side * rng.uniform(0.95, 1.35)
            pinna_dir = (math.cos(pinna_angle), math.sin(pinna_angle))
            # A row of small lobed leaflets along each pinna.
            leaflet_count = max(2, int(length / 0.016))
            for k in range(leaflet_count):
                u = (k + 0.4) / leaflet_count
                cx = bp[0] + pinna_dir[0] * length * u
                cz = bp[1] + pinna_dir[1] * length * u
                ll = (0.052 * max(0.17, 1.0 - u * 0.72)) * rng.uniform(0.85, 1.15)
                ll = min(ll, 0.050)
                ang = pinna_angle + side * rng.uniform(-0.15, 0.15)
                # Avoid making the fern wider than the texture near the tips.
                if abs(cx) + ll * 0.45 > 0.47:
                    continue
                b.leaf((cx, cz), ang, ll * 1.65, ll * 0.42, rng.uniform(0.55, 0.95), rng.uniform(-0.06, 0.15), rng.uniform(-0.2, 0.2), rng.uniform(-0.15, 0.25), flat_base=0.6)
    # Terminal pinna.
    b.leaf(tuple(main_pts[-1]), math.pi / 2.0, 0.065, 0.022, 0.88, 0.04, 0.1, 0.15)
    finish(b, "FernFrond")


def sedge():
    """Tall riverside grass/sedge clump with a few seed heads."""
    rng = random.Random(8317)
    b = Builder()
    for i in range(26):
        angle = math.pi / 2.0 + rng.uniform(-0.52, 0.52)
        length = rng.uniform(0.28, 0.70)
        width = rng.uniform(0.010, 0.023)
        depth = rng.uniform(-0.14, 0.18)
        base = (rng.uniform(-0.03, 0.03), -0.48 + rng.uniform(0.0, 0.05))
        lum = rng.uniform(0.40, 0.95) * (0.78 if depth > 0.07 else 1.0)
        b.leaf(base, angle, length, width, lum, depth, rng.uniform(-0.55, 0.55),
               rng.uniform(-0.25, 0.55), flat_base=0.82)
    for i in range(5):
        angle = math.pi / 2.0 + rng.uniform(-0.34, 0.34)
        length = rng.uniform(0.42, 0.74)
        base = (rng.uniform(-0.025, 0.025), -0.48)
        points = []
        for k in range(5):
            u = k / 4.0
            points.append((base[0] + math.cos(angle) * length * u + 0.02 * math.sin(u * 3.0 + i),
                           base[1] + math.sin(angle) * length * u))
        b.ribbon(points, [0.006 * (1.0 - k / 4.0) + 0.0016 for k in range(5)],
                 (0.24, 0.21, 0.11), (0.34, 0.29, 0.15), -0.015)
        tip = points[-1]
        b.leaf((tip[0], tip[1] - 0.035), angle + rng.uniform(-0.20, 0.20),
               rng.uniform(0.060, 0.085), rng.uniform(0.018, 0.026),
               rng.uniform(0.55, 0.90), rng.uniform(-0.025, 0.03), 0.05, 0.25, flat_base=0.78)
    finish(b, "SedgeSpray")


if __name__ == "__main__":
    broadleaf()
    needle_bough("CanopyFir", 8102, "fir")
    needle_bough("CanopyPine", 5203, "pine")
    fern()
    sedge()
    print("FOLIAGE TEXTURES DONE ->", OUT)
