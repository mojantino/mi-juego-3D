"""Run with Blender 5.3 -b --factory-startup --python tools/sculpt-crags.py."""
from pathlib import Path
from math import sin, cos, tau
import bpy
import random

root = Path(__file__).resolve().parents[1]
art = root / 'art' / 'm03'
art.mkdir(parents=True, exist_ok=True)
export = root / 'Open Empires' / 'Assets' / 'Valley' / 'M03'
bpy.ops.wm.read_factory_settings(use_empty=True)
for variant in range(6):
    rng = random.Random(9843 + variant)
    count = 15
    verts, faces = [], []
    slope = rng.uniform(-.29,.29)
    skew = rng.uniform(-.35,.35)
    angles = [(j+rng.uniform(-.27,.27))*tau/count for j in range(count)]
    ribs = [rng.uniform(.83,1.1) for _ in angles]
    phase = rng.random()*tau
    # Eroded ledges with a recessed bedding plane and a broken cap.
    layers = [(-.74,.79),(-.08,1),(.26,1),(.33,.86),(.38,.94),(.71,.83),(.86,.7),(.96,.43),(1,.13)]
    for i,(z,radius) in enumerate(layers):
        for j,a in enumerate(angles):
            r = ribs[j]*radius*(1+.09*sin(3*a+phase)+rng.uniform(-.06,.06))
            x,y = r*cos(a),r*sin(a)
            h = z+slope*x+.046*sin(4*a+phase)+.045*cos(3*a+z)+rng.uniform(-.018,.018)
            verts.append((x+skew*z,y*.8,h))
            if i:
                k = i*count+j
                t = i*count+(j+1)%count
                faces.extend([(k-count,t-count,t),(t,k,k-count)])
    for j in range(1,count-1):
        m = len(verts)-count
        faces.extend([(0,j+1,j),(m,m+j,m+j+1)])
    name = f'Gneiss{variant}'
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = ((variant%3-1)*3, (variant//3)*3,0)
    # Export standalone triangulated objects in Y-up space, without layout offsets.
    with (export / (name+'.obj')).open('w',encoding='ascii') as out:
        out.write(f'o {name}\ns 1\n')
        for x,y,z in verts:
            out.write(f'v {x:.5f} {z:.5f} {-y:.5f}\n')
        for a,b,c in faces:
            out.write(f'f {a+1} {b+1} {c+1}\n')
bpy.ops.wm.save_as_mainfile(filepath=str(art/'Gneiss.blend'))
