"""Run with --design ARACHNE_EXE to rebuild the source. Run in Blender to bake the saved .arcd."""
from pathlib import Path
from math import pi, sin, cos, radians
import subprocess
import json
import sys
import tempfile
import zipfile

here = Path(__file__).resolve().parent
root = here.parents[1]
archive = here / "LookingGlass.arcd"
# These finishes map to the palette in LookingGlass.shader.
colors = {"Bronze":"925027", "Gold":"E7AE52", "Enamel":"133254",
          "Silver":"A5D8EA", "Opal":"4CCFCE", "Ivory":"F5E2AA"}


def design(exe, tmp):
    parts = []
    def add(name, shape, xyz, size, finish, rot=(0,0,0), bevel=0):
        parts.append(dict(name=name, shape=shape, rotation=list(rot),
                          position=[v/1000 for v in xyz], size=[v/1000 for v in size],
                          material=dict(name=finish, color="#"+colors[finish],
                                        metallic=.72 if finish in ("Bronze","Gold") else .22, roughness=.28)))

        if bevel and (shape=="cube" or size[0]==size[2]):
            parts[-1]["bevel"]=bevel/1000

    # Turned foot and a pair of pivot posts. All measurements in millimetres.
    for i,(w,h,d,y,c) in enumerate([(208,10,145,5,"Bronze"),(204,4,141,12,"Gold"),
                                   (192,12,132,20,"Enamel"),(187,3,127,27,"Gold"),
                                   (177,6,117,31,"Bronze"),(164,3,107,35,"Enamel")]):
        add(f"Plinth{i}", "cylinder", (0,y,0), (w,h,d), c, bevel=min(2,h*.25))
    for side in [-1,1]:
        x=side*109
        add(f"Scroll{side}","cube",(side*83,42,0),(76,13,22),"Gold",(0,0,side*19),4)
        for k,(y,h,w,c) in enumerate([(59,25,22,"Bronze"),(67,7,25,"Gold"),(143,148,12,"Gold"),
                                      (138,96,14,"Enamel"),(91,5,19,"Gold"),(186,5,19,"Gold"),
                                      (205,18,20,"Bronze"),(214,4,24,"Gold")]):
            add(f"Post{side}_{k}","cylinder",(x,y,0),(w,h,w),c,bevel=1)
        add(f"Pivot{side}","cylinder",(side*106,223,0),(19,31,19),"Gold",(0,0,90),2)
        add(f"Pin{side}", "sphere", (side*110,223,0), (24,24,24),"Bronze")
        add(f"Stud{side}", "sphere", (side*110,223,-11), (11,11,6),"Opal")

    # A shallow recline lets the button face someone standing over the desk.
    tilt=radians(19)
    def face(name,shape,x,y,z,w,h,d,c,turned=False):
        pos=(x,223+y*cos(tilt)-z*sin(tilt),y*sin(tilt)+z*cos(tilt))
        if turned:
            add(name,shape,pos,(w,d,h),c,(109,0,0),min(1.4,d*.2))
        else:
            add(name,shape,pos,(w,h,d),c,(19,0,0))
    for k,(w,h,z,d,c) in enumerate([(192,242,0,16,"Bronze"),(190,240,-6,9,"Gold"),
                                     (181,231,-10,5,"Enamel"),(164,214,-12,5,"Gold"),
                                     (154,204,-14,4,"Bronze"),(150,200,-16,3,"Silver"),
                                     (165,212,8,4,"Enamel"),(144,190,10,3,"Bronze")]):
        face(f"Frame{k}","cylinder",0,0,z,w,h,d,c,True)
    for i in range(32):
        a=i*pi/16
        w=6.2 if i%4==0 else 3.4
        face(f"Pearl{i}","sphere",86*sin(a),111*cos(a),-13,w,w,4,"Opal" if i%4==0 else "Ivory")
    for j in range(-2,3):
        face(f"Tiara{j}","sphere",j*9,117-abs(j)*1.5,-8,11,37-abs(j)*9,8,"Gold")
    face("Moonstone","sphere",0,119,-14,12,19,7,"Opal")

    project=tmp/"glass.json"
    source=tmp/"parts.json"
    source.write_text(json.dumps(parts),encoding="utf-8")
    def run(*args):
        subprocess.run([exe,*args,"--file",project,"--data-dir",tmp,"--brief"],
                       check=True, stdout=subprocess.DEVNULL)
    run("project","create","--name","Looking Glass")
    run("part","add","--from",source)
    run("project","save","--output",archive,"--replace")
    print("Arachne parts:",len(parts))


def bake(tmp):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    glb=tmp/"glass.glb"
    with zipfile.ZipFile(archive) as bundle:
        glb.write_bytes(bundle.read("registration/model.glb"))
    bpy.ops.import_scene.gltf(filepath=str(glb))
    pieces=list(bpy.context.scene.objects)
    for obj in pieces:
        mesh=obj.data
        finish=obj.material_slots[0].material.name.split(".")[0]
        code=list(colors).index(finish)
        # Pack the material index in UV0, so the whole ornament uses one draw.
        mesh.materials.clear()
        while mesh.uv_layers:
            mesh.uv_layers.remove(mesh.uv_layers[0])
        layer=mesh.uv_layers.new()
        for sample in layer.data:
            sample.uv=(code,0)
        obj.select_set(True)
    bpy.context.view_layer.objects.active=pieces[0]
    bpy.ops.object.join()
    obj=bpy.context.object
    obj.name="LookingGlass"
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=str(root/"Assets/Season/Models/LookingGlass.fbx"),
                              use_selection=True, object_types={'MESH'}, apply_unit_scale=True,
                              apply_scale_options='FBX_SCALE_UNITS', bake_anim=False,
                              bake_space_transform=True,axis_forward='-Z',axis_up='Y',
                              path_mode='STRIP')


if __name__=="__main__":
    (root/"Logs").mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=root/"Logs") as temp:
        if "--design" in sys.argv:
            design(sys.argv[sys.argv.index("--design")+1],Path(temp))
        else:
            bake(Path(temp))
