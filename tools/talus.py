"""Run with Blender -b --factory-startup --python tools/talus.py from repo root."""
import bpy, random, math, zlib, struct
from pathlib import Path
import numpy as np
from mathutils import Vector

root=Path(__file__).resolve().parents[1]
out=root/'Open Empires/Assets/Valley/Resources/Talus'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(9217)
u=rng.uniform
# Fractured sandstone: cut corners, tilted bedding planes and stepped spalls.
for index in range(12):
    wall=index<6
    ring=[(-1,-u(.38,.85)),(-u(.42,.88),-1),(-.13,-u(.9,1.14)),
          (u(.23,.72),-u(.84,1.1)),(1,-u(.22,.83)),(1,u(.38,.79)),
          (u(.25,.78),1),(-u(.3,.86),1),(-1,u(.35,.8))]
    tiers=[(-.25,1.07,0),(.07,1.03,0)] if wall else [(-.62,.76,0),(-.08,1.05,0)]
    for j in range(1+index%3 if wall else index%2):
        t=.24+.245*j+u(-.09,.08)
        tiers.extend([(t-.038,1,0),(t,.90,.05),(t+.038,1,u(-.11,.07))])
    tiers.extend([(.88,.97 if wall else .81,0),(1,u(.68,.89) if wall else u(.38,.72),.04)])
    v=[];f=[];n=len(ring)
    lean=u(-.18,.18);dip=u(-.11,.13);strike=u(-.09,.09)
    for k,(h,r,shift) in enumerate(tiers):
        for j,(x,y) in enumerate(ring):
            a=u(-.052,.052)
            z=h+dip*x+strike*y+.034*math.sin(1.7*j+index)
            v.append((x*(r+a)+lean*h,y*(r+a)+shift+u(-.036,.036),z))
            if k:
                b=k*n+j;c=k*n+(j+1)%n
                f.append((b-n,c-n,c,b))
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
    mesh=bpy.data.meshes.new('Bed%02d'%index)
    mesh.from_pydata(v,[],f);mesh.update()
    obj=bpy.data.objects.new(mesh.name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=(index%4*3.2,index//4*3.5,0)
    bpy.context.view_layer.objects.active=obj
    # Retain nondestructive sculpt stack in the source library.
    bevel=obj.modifiers.new('Chipped edges','BEVEL')
    bevel.width=.046 if wall else .084;bevel.segments=2
    sub=obj.modifiers.new('Sculpt grid','SUBSURF')
    sub.subdivision_type='SIMPLE';sub.levels=3;sub.render_levels=4
    noise=bpy.data.textures.new('Faults%d'%index,'CLOUDS')
    noise.noise_scale=.19;noise.noise_depth=2
    disp=obj.modifiers.new('Weathering','DISPLACE');disp.texture=noise;disp.strength=.088
    for lod in (0,1):
        sub.show_viewport=disp.show_viewport=False
        bevel.segments=1;bevel.show_viewport=not lod
        dg=bpy.context.evaluated_depsgraph_get()
        src=obj.evaluated_get(dg);m=src.to_mesh();m.calc_loop_triangles()
        with (out/('Bed%d_%d.obj'%(index,lod))).open('w') as stream:
            for vertex in m.vertices:
                x,y,z=vertex.co
                stream.write(f'v {-x:.5f} {z:.5f} {y:.5f}\n')
            for tri in m.loop_triangles:
                stream.write('f %d %d %d\n'%tuple(i+1 for i in tri.vertices))
        src.to_mesh_clear()
    sub.show_viewport=disp.show_viewport=bevel.show_viewport=True;bevel.segments=2
srcdir=root/'art/Talus'
srcdir.mkdir(parents=True,exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(srcdir/'Quarry.blend'),compress=True)

# Periodic high resolution relief baked to tangent slope, AO, roughness and moisture.
N=1024
y,x=np.indices((N,N))/N
rand=np.random.default_rng(763)
def field(nx,ny):
    a=rand.random((ny,nx));i=x*nx;j=y*ny
    s=i%1;t=j%1;s=s*s*(3-2*s);t=t*t*(3-2*t)
    i=i.astype(int);j=j.astype(int)
    return ((1-s)*a[j,i]+s*a[j,(i+1)%nx])*(1-t)+((1-s)*a[(j+1)%ny,i]+s*a[(j+1)%ny,(i+1)%nx])*t
def png(name,channels):
    data=(np.stack(channels,-1).clip(0,1)*255).astype('uint8')
    def chunk(tag,buf):
        return struct.pack('>I',len(buf))+tag+buf+struct.pack('>I',zlib.crc32(tag+buf))
    buf=b''.join(b'\0'+row.tobytes() for row in data)
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',N,N,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(buf))+chunk(b'IEND',b''))
a,b,c,d,e=[field(n,n) for n in (4,13,44,138,430)]
grit=rand.random((N,N))
bed=field(8,78)
warp=.295*a+.094*b+.032*c+.011*d
crack=np.minimum(abs((y*3+x+.9*warp)%1-.5),abs((x*4-y+warp*2)%1-.5))
cut=np.clip(1-crack*39,0,1)**2*np.clip((.65*b+.35*c-.43)*3.1,0,1)*.52
h=.28*a+.16*b+.10*c+.047*d+.025*e+.055*bed-.105*cut
dx,dy=np.gradient(h)
ao=1-.46*cut-np.maximum(0,(np.roll(h,9,0)+np.roll(h,-9,0)-2*h)*1.6)
tone=.37+.15*b+.14*c+.10*d+.07*grit+.08*bed
png('Ochre',[tone,tone*.924,tone*.84+.035*a,ao])
png('Relief',[.5-dy*7,.5+dx*7,.55+.29*d+.08*bed,.45*a+.32*b+.23*c])
m=.31*b+.25*c+.19*d+.20*e+.05*grit
png('Lichen',[m,.46*e+.34*d+.20*grit,.51*a+.34*c+.15*d,.5+.36*(e-d)])
print('Quarry ready')
