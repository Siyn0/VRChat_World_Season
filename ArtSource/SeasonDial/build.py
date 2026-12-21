"""Run with Blender 5.2 --background --factory-startup --python build.py"""
import bpy, math, json, zipfile, random, sys
from math import pi,cos,sin,radians,sqrt,asin,atan2
from mathutils import Matrix,Vector
from pathlib import Path
src=Path(__file__).resolve().parent
dest=src.parent.parent/'Assets/Season/Models/SeasonDial'
tmp=src.parent.parent/'Logs/Dial'
tmp.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
rng=random.Random(571)
V=Vector
T=Matrix.Rotation(radians(25),3,'X')
origin=V((0,0,151))
tau=pi*2
def polar(t,r):return r*cos(t),r*sin(t)
def uv(px,py):return (px/2048,1-py/2048)
palette='Brass Gold Patina Night Edge Ink Rose Jade Amber Ice Petal Leaf Maple Frost Ivory Blush Snow Bark Peacock Wood Glass'.split()
swatch={k:uv(24+i%7*30,24+i//7*30) for i,k in enumerate(palette)}
def atlas_material():
    m=bpy.data.materials.new('SeasonEnamel')
    m.use_nodes=True
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    bs=nodes.get('Principled BSDF')
    def tex(name):
        a=nodes.new('ShaderNodeTexImage')
        a.image=bpy.data.images.load(str(dest/name))
        a.image.pack()
        return a
    col=tex('Dial.png')
    col.location=(-630,390)
    link(col.outputs[0],bs.inputs['Base Color'])
    mask=tex('Finish.png')
    mask.image.colorspace_settings.name='Non-Color'
    mask.image.alpha_mode='CHANNEL_PACKED'
    mask.location=(-800,30)
    sep=nodes.new('ShaderNodeSeparateColor')
    sep.location=(-450,80)
    link(mask.outputs[0],sep.inputs[0])
    link(sep.outputs[0],bs.inputs['Metallic'])
    sub=nodes.new('ShaderNodeMath')
    sub.operation='SUBTRACT'
    sub.inputs[0].default_value=1
    sub.location=(-440,-100)
    link(mask.outputs[1],sub.inputs[1])
    link(sub.outputs[0],bs.inputs['Roughness'])
    bs.inputs['Coat Weight'].default_value=.16
    return m
enamel=atlas_material()
glass=bpy.data.materials.new('Crystal')
glass.use_nodes=True
tree=glass.node_tree
node=tree.nodes.new
wire=tree.links.new
bs=tree.nodes.get('Principled BSDF')
bs.inputs['Base Color'].default_value=(.22,.8,.94,1)
bs.inputs['Roughness'].default_value=.105
bs.inputs['Metallic'].default_value=.55
mix=node('ShaderNodeMixShader')
wire(node('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
wire(bs.outputs[0],mix.inputs[2])
f=node('ShaderNodeFresnel')
f.inputs[0].default_value=1.32
add=node('ShaderNodeMath')
add.operation='ADD'
add.inputs[1].default_value=.085
wire(f.outputs[0],add.inputs[0])
wire(add.outputs[0],mix.inputs[0])
wire(mix.outputs[0],tree.nodes.get('Material Output').inputs[0])
# All solid surfaces share one atlas. Each group has one local pivot in mm.
batches={}
def group(name,pivot=(0,0,0)):
    global points,faces,coords,smooth
    points,faces,coords,smooth=batches.setdefault(name,([],[],[],[],V(pivot)))[:4]
def vert(p):
    points.append(V(p))
    return len(points)-1
def face(indices,key,soft=False,tex=None):
    faces.append(indices)
    smooth.append(soft)
    coords.extend(tex if tex else [swatch[key]]*len(indices))
def strip(a,b,key,soft=False):
    for i in range(len(a)):
        j=(i+1)%len(a)
        face([a[i],a[j],b[j],b[i]],key,soft)
def turned(pos,profile,key,n=32,hollow=False,rot=None):
    rows=[]
    for r,z in profile:
        row=[]
        for i in range(n):
            v=V((*polar(i*tau/n,r),z))
            row.append(vert(V(pos)+(rot@v if rot else v)))
        rows.append(row)
    for j in range(len(rows) if hollow else len(rows)-1):
        a,b=rows[j],rows[(j+1)%len(rows)]
        for i in range(n):
            k=(i+1)%n
            tex=None
            if key=='Wood':
                tex=[uv(30+1980*s/n,1962-128*h/(len(rows)-1)) for s,h in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]]
            face([a[i],a[k],b[k],b[i]],key,abs(profile[j][1]-profile[(j+1)%len(rows)][1])>.0001,tex)
    if not hollow:
        face(rows[0][::-1],key)
        face(rows[-1],key)
def disk(pos,r,h,key,n=32,b=0,rot=None):
    profile=[(r,-h/2),(r,h/2)]
    if b:profile=[(r-b,-h/2),(r,-h/2+b),(r,h/2-b),(r-b,h/2)]
    turned(pos,profile,key,n,False,rot)
def ring(pos,r,w,h,key,n=48):
    turned(pos,[(r,-h/2),(r,h/2),(r-w,h/2),(r-w,-h/2)],key,n,True)
def sphere(pos,r,key,n=10,bands=6,soft=True):
    x,y,z=pos
    a,b,c=(r,r,r) if isinstance(r,(float,int)) else r
    bottom=vert((x,y,z-c))
    top=vert((x,y,z+c))
    for j in range(1,bands):
        f=pi*j/bands
        row=[vert((x+a*sin(f)*cos(i*tau/n),y+b*sin(f)*sin(i*tau/n),z-c*cos(f))) for i in range(n)]
        if j==1:
            for i in range(n):face([bottom,row[i],row[i-1]],key,soft)
        else: strip(last,row,key,soft)
        last=row
    for i in range(n):face([row[i-1],row[i],top],key,soft)
def rod(a,b,r,s,key,n=8):
    v=V(b)-V(a)
    turned((V(a)+V(b))*.5,[(r,-v.length/2),(s,v.length/2)],key,n,False,v.to_track_quat('Z','Y').to_matrix())
def relief(path,z,h,key):
    # Outline is viewed from +Z.
    if sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(path,path[1:]+path[:1]))<0:path=path[::-1]
    bot=[vert((x,y,z)) for x,y in path]
    top=[vert((x,y,z+h)) for x,y in path]
    strip(bot,top,key)
    face(bot[::-1],key)
    face(top,key)
def center(t,r):return V((sin(t)*r,cos(t)*r))
def star(x,y,r,z,key):
    relief([(x+a,y+b) for i in range(8) for a,b in [polar(i*pi/4,r if i%2==0 else r*.28)]],z,.65,key)
def plaque(y,z,w,h,key,letter=False):
    row=[vert((x,y,k)) for x,k in [(-w/2,z-h/2),(w/2,z-h/2),(w/2,z+h/2),(-w/2,z+h/2)]]
    face(row,key,False,[uv(310,2045),uv(714,2045),uv(714,1972),uv(310,1972)] if letter else None)
# Read the actual chassis mesh. Retessellate turned parts using Arachne's saved dimensions.
with zipfile.ZipFile(src/'Chassis.arcd') as pkg:(tmp/'base.glb').write_bytes(pkg.read('registration/model.glb'))
bpy.ops.import_scene.gltf(filepath=str(tmp/'base.glb'))
parts={p['name']:p for p in json.loads((src/'Chassis.json').read_text())['parts']}
buttons=['Spring','Summer','Autumn','Winter']
for o in list(scene.objects):
    name=o.name
    p=parts[name]
    key=p['material']['name']
    pos=o.matrix_world.translation*1000
    size=V(p['size'])*1000
    base=name.startswith('Base')
    if not base:pos=T.transposed()@(pos-origin)
    if name.startswith('Seal'):
        i=int(name[4])
        group(buttons[i],(*center(i*pi/2,176),0))
    elif name.startswith('Winder'):group('Crown',(218,0,-23))
    elif base:group('Pedestal')
    else:group('Housing')
    if p['shape']=='cube':
        vs=[vert((o.matrix_world@v.co)*1000) for v in o.data.vertices]
        for poly in o.data.polygons:
            idx=[vs[i] for i in poly.vertices]
            tex=[uv(1024+points[i].x*4.5,1896-3.8*(points[i].z-pos.z)+.16*points[i].y) for i in idx] if key=='Wood' else None
            face(idx,key,True,tex)
    elif p['shape']=='ring':
        r=size.x*.5
        ring(pos,r,r-p['radius']*1000,size.y,key,112 if r>100 else 64)
    else:
        r=size.x*.5
        disk(pos,r,size.y,key,112 if r>100 else 40 if r>25 else 24,p.get('bevel',0)*1000,Matrix.Rotation(pi/2,3,'Y') if name.startswith('Winder') else None)
    bpy.data.objects.remove(o,do_unlink=True)
group('Pedestal')
plaque(-147,26,110,23,'Gold')
plaque(-147.3,26,106,20,'Night',True)
for s in [-1,1]:
    sphere((48*s,-147.6,26),(2.3,1.3,2.3),'Gold')
    for y in [-109,109]:
        disk((s*164,y,44.4),9,2,'Brass',24)
        disk((s*164,y,45.7),6,1,'Jade',18)
group('Crown')
for j in range(28):
    y,z=polar(j*tau/28,18)
    rod((232,y,z-23),(250,y,z-23),1.05,1.05,'Gold',6)
group('Housing')
# Circular atlas panel, the removable calendar ring and case detailing.
def plate(r1,r2,z,n=144):
    for i in range(n):
        t,u=tau*i/n,tau*(i+1)/n
        q=[polar(t,r2),polar(u,r2),polar(u,r1)]
        if r1:q.append(polar(t,r1))
        face([vert((x,y,z)) for x,y in q],'Night',False,[uv(1024+4*x,910-4*y) for x,y in q])
plate(0,111,.35)
plate(148,204,.35)
group('Calendar')
plate(110,149,.4)
group('Housing')
for i in range(48):
    a=tau*i/48
    x,y=polar(a,208)
    disk((x,y,5.25),1.55,.9,'Gold',8)
    if i%6==3:
        x,y=polar(a,176)
        disk((x,y,2),7,3.6,'Gold',18,.6)
        sphere((x,y,4),(5,5,3.7),'Peacock',10,4,False)
    if i%2==0:
        x,y=polar(a,88)
        disk((x,y,3.5),1.6,1,'Gold',10)
    if i%2==1:
        x,y=polar(a,211.4)
        v=V((cos(a),sin(a),0))
        rod((x,y,-23),V((x,y,-23))+v*2,3.8,3,'Brass',12)
for i in range(8):
    x,y=polar(i*pi/8,69)
    star(x,y,4 if i%2 else 6,1,'Gold')
# Enamel reliefs. The raised gold bevel sits underneath each coloured inlay.
def inlay(i,x,y,path,a,key,z=11.5):
    off=center(i*pi/2,176)+V((x,y))
    def pts(s):return [tuple(off+V((s*(u*cos(a)-v*sin(a)),s*(u*sin(a)+v*cos(a))))) for u,v in path]
    relief(pts(1.09),z,1.25,'Gold')
    relief(pts(.93),z+1.23,.96,key)
group('Spring')
for j in range(5):
    a=tau*j/5
    inlay(0,0,0,[(0,1),(-6,7),(-8,13),(-6,18),(-3,21),(0,18),(3,21),(6,18),(8,13),(6,7)],a,'Petal')
    x,y=polar(a+pi/2,9.5)
    rod((0,176,14),(x,176+y,14),.7,.35,'Ivory',5)
    sphere((x,176+y,14),1.3,'Ivory',6,3)
sphere((0,176,14),(4.4,4.4,2.4),'Gold')
group('Summer')
for a,l in [(.92,25),(-1.04,21),(-.17,34)]:
    inlay(1,-2,-13,[(0,0),(-6,l*.3),(-6,l*.55),(-3,l*.78),(0,l),(4,l*.76),(6,l*.5),(5,l*.25)],a,'Leaf')
    rod((174,-13,14),(174-sin(a)*l*.82,-13+cos(a)*l*.82,14),.9,.24,'Jade',6)
group('Autumn')
half=[(0,21),(4,12),(3,7),(13,14),(11,5),(9,2),(20,5),(17,-2),(10,-7),(14,-12),(3,-10),(0,-12)]
inlay(2,0,0,half+[(-a,b) for a,b in half[-2:0:-1]],0,'Maple')
for x,y in [(0,15),(-10,10),(10,10),(-16,2),(16,2),(0,-20)]:
    rod((0,-184,14),(x,-176+y,14),.95,.38,'Gold',6)
group('Winter')
for j in range(6):
    a=tau*j/6
    inlay(3,0,0,[(-1.5,1),(-1.5,10),(-6,14),(-5,16),(-1.5,13),(-1.5,19),(0,22),(1.5,19),(1.5,13),(5,16),(6,14),(1.5,10),(1.5,1)],a,'Frost')
sphere((-176,0,14),(5,5,3),'Ice',10,4,False)
# Meshing spur wheels. Pitch radius = teeth * 0.925mm, centres share an orbit.
gear_teeth=[14,18,14,18,14,18,14]
pitch=.925
orbit=67.4
steps=[2*asin((a+b)*pitch/(2*orbit)) for a,b in zip(gear_teeth,gear_teeth[1:])]
angle=-pi/2-sum(steps)/2
for i,n in enumerate(gear_teeth):
    x,y=polar(angle,orbit)
    if i==0:phase=0
    else:
        towards=atan2(y-last_y,x-last_x)
        phase=towards+pi-(pi-(towards-phase)*gear_teeth[i-1])/n
    group('Gear%d_%d'%(i+1,n),(x,y,4))
    last_x,last_y=x,y
    if i<len(steps):angle+=steps[i]
    r=n*pitch
    tint='Brass' if i%2==0 else 'Gold'
    edge=[]
    for j in range(n):
        for d,offset in [(-.33,-2),(-.14,1.5),(.14,1.5),(.33,-2)]:
            t=phase+tau*(j+d)/n
            edge.append((t,r+offset))
    def wheel(inner,outer,z):
        return [vert((x+cos(t)*(rad if outer else inner),y+sin(t)*(rad if outer else inner),z)) for t,rad in edge]
    rows=[wheel(0,True,2.5),wheel(0,True,6),wheel(r-4.2,False,6),wheel(r-4.2,False,2.5)]
    for k in range(4):strip(rows[k],rows[(k+1)%4],tint if k==1 else 'Brass')
    for j in range(5):
        t=tau*j/5+phase
        relief([(x+u*cos(t)-v*sin(t),y+u*sin(t)+v*cos(t)) for u,v in [(2,-1.45),(r-3,-1.1),(r-3,1.1),(2,1.45)]],3,2.6,tint)
    disk((x,y,4.2),4.8,6.8,'Patina',20)
    disk((x,y,7.65),3.7,1.2,'Gold',16)
    sphere((x,y,8.6),(2.3,2.3,1.3),'Peacock',8,4,False)
# Compass hand rotates over the train. Its tip stops just short of the calligraphy.
group('Hand',(0,0,13))
ring((0,0,14.2),51,4,2,'Gold',80)
relief([(-3.8,49),(-3.3,74),(-10,82),(0,111),(10,82),(3.3,74),(3.8,49)],13,3,'Gold')
relief([(0,74),(-6,83),(0,103),(6,83)],16.05,.65,'Rose')
sphere((0,83,17),(3,4.5,1.65),'Petal',8,4,False)
relief([(-4,-49),(-7,-60),(0,-72),(7,-60),(4,-49)],13,3,'Gold')
sphere((0,-60,16),(3.5,5,1.8),'Peacock',8,5,False)
# Floating miniature flowering tree, growing toward the upper edge of the dial.
group('Garden',(0,0,38))
sphere((0,-23,33),(21,4.6,13),'Brass',20,6)
sphere((0,-21,36),(20,5.5,13),'Jade',20,6)
for i in range(15):
    x=rng.uniform(-17,17)
    sphere((x,rng.uniform(-23,-18),rng.uniform(38,46)),(4,3,3),rng.choice(['Jade','Leaf','Peacock']),7,4,False)
def limb(path,c='Bark'):
    for a,b in zip(path,path[1:]):
        rod(a[:3],b[:3],a[3],b[3],c,7)
    for x,y,z,r in path[1:-1]:sphere((x,y,z),r,c,7,4)
limb([(-4,-22,33,5),(1,-12,34,4),(3,-6,36,3.5),(-2,2,38,2.7),(-1,11,37,2),(7,22,39,1)])
for i in range(6):
    x,z=polar(i*tau/6,15)
    limb([(-1,-15,34,2.3),(x*.55,-17,33+z*.5,1.3),(x,-20,33+z*.65,.55)])
for x,y,z,bx,by in [(-25,1,40,3,-8),(23,1,34,1,-9),(-15,14,36,-1,2),(14,12,41,1,-2),(5,21,37,-1,9),(-21,6,28,2,-7),(19,8,27,-1,1)]:
    limb([(bx,by,35,1.9),(x*.6,by+(y-by)*.4,z,1.5),(x,y,z,.6)])
    for j in range(12):
        tx=x+rng.uniform(-6,6)
        ty=y+rng.uniform(-1,5)
        tz=z+rng.uniform(-6,6)
        s=rng.uniform(3.1,5.9)
        shade='Blush' if j<5 else 'Petal' if j<10 else 'Snow'
        if j>=5:ty+=3
        if j>=10:ty+=1.5
        s=min(s,40.6-V((tx,ty,tz-38)).length)
        if s>1:sphere((tx,ty,tz),(s,s*.76,s),shade,7,4,False)
for i in range(45):
    a=rng.uniform(0,tau)
    x,y=polar(a,rng.uniform(22,35))
    sphere((x,y,39+rng.uniform(-9,9)),rng.uniform(.45,1.1),rng.choice(['Ivory','Petal','Gold']),5,3,False)
group('Crystal',(0,0,38))
sphere((0,0,38),41,'Glass',48,28)
objects=[]
for name,(pts,fs,uvs,shading,pivot) in batches.items():
    mesh=bpy.data.meshes.new(name+'Mesh')
    # Bake the static 25 degree incline. Motion uses the common dial normal.
    def world(v):return (v if name=='Pedestal' else T@v+origin)*.001
    pos=world(pivot)
    mesh.from_pydata([world(p)-pos for p in pts],[],fs)
    mesh.update()
    layer=mesh.uv_layers.new(name='DialAtlas')
    assert len(uvs)==len(mesh.loops)
    for loop,tex in zip(layer.data,uvs):loop.uv=tex
    for poly,s in zip(mesh.polygons,shading):poly.use_smooth=s
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    obj.location=pos
    mesh.materials.append(glass if name=='Crystal' else enamel)
    objects.append(obj)
    obj.select_set(True)
    print('DIAL',name,len(pts),sum(len(p)-2 for p in fs))
bpy.context.view_layer.objects.active=objects[0]
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(dest/'SeasonDial.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_triangles=True,path_mode='STRIP')
def aim(o,target):
    o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def light(pos,power,w,h,color):
    bpy.ops.object.light_add(type='AREA',location=pos)
    l=bpy.context.object
    l.data.energy=power
    l.data.color=color
    l.data.shape='RECTANGLE'
    l.data.size=w
    l.data.size_y=h
    aim(l,(0,0,.15))
light((-.45,-.36,.76),10,.42,.52,(1,.85,.68))
light((.53,-.25,.32),4,.25,.42,(.8,.9,1))
light((.18,.4,.57),14,.55,.14,(1,.74,.44))
light((-.48,.26,.3),6,.12,.46,(.45,.82,1))
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.32,.36,.43)
bpy.ops.mesh.primitive_plane_add(size=10,location=(0,0,-.0003))
ground=bpy.context.object
ground.name='Studio surface'
m=bpy.data.materials.new('Slate velvet')
m.use_nodes=True
p=m.node_tree.nodes.get('Principled BSDF')
p.inputs['Base Color'].default_value=(.011,.023,.045,1)
p.inputs['Roughness'].default_value=.56
ground.data.materials.append(m)
bpy.ops.object.camera_add(location=(.31,-.95,.80))
camera=bpy.context.object
aim(camera,(.012,0,.127))
camera.data.lens=56
camera.data.sensor_fit='VERTICAL'
camera.data.clip_start=.01
scene.camera=camera
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1440
scene.render.resolution_y=1200
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(src/'SeasonDial.png')
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'SeasonDial.blend'),compress=True)
if '--draft' in sys.argv:
    scene.render.resolution_percentage=65
    scene.cycles.samples=6
    scene.render.filepath=str(tmp/'draft.png')
bpy.ops.render.render(write_still=True)
if '--draft' not in sys.argv:
    camera.location=(.019,-.46,1.137)
    aim(camera,(.019,0,.151))
    camera.data.lens=48
    scene.render.resolution_x=1450
    scene.render.resolution_y=1450
    scene.render.filepath=str(src/'Face.png')
    bpy.ops.render.render(write_still=True)
