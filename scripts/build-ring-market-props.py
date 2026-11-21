"""Author the night-market toys and buyback basket in Blender, then round-trip each FBX."""
import importlib.util
import json
import math
import shutil
import sys
from pathlib import Path

import bpy
from mathutils import Vector

spec = importlib.util.spec_from_file_location("p0", Path(__file__).with_name("build-stall-models.py"))
p0 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p0)
source = p0.REPO / "sources/art/proto-013-ring-toss/market-20261121"
source.mkdir(exist_ok=True)
box, ball, tube, rod, torus = p0.box, p0.sphere, p0.cylinder, p0.rod, p0.torus
p0.PALETTE.update({
    "milk": (.93,.80,.57,1), "glaze": (.81,.91,.78,1), "turquoise": (.055,.49,.47,1),
    "marigold": (.97,.50,.042,1), "vermilion": (.76,.13,.056,1), "teal": (.035,.21,.23,1),
    "charcoal": (.04,.075,.08,1), "copper": (.53,.24,.072,1), "bamboo": (.68,.39,.13,1),
})


def panel(name, verts, faces, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return p0.finish(obj, name, material)


def lathe(name, rings, tone, segments=28):
    verts = [(r*math.cos(i*math.tau/segments), r*math.sin(i*math.tau/segments), z)
             for z,r in rings for i in range(segments)]
    faces = []
    for k in range(len(rings)-1):
        for i in range(segments):
            a = k*segments+i
            b = k*segments+(i+1)%segments
            faces.append((a,b,b+segments,a+segments))
    faces.append(tuple(reversed(range(segments))))
    faces.append(tuple(range(len(verts)-segments,len(verts))))
    return panel(name, verts, faces, tone)


def pinwheel():
    tube("Weighted base",(0,0,.037),.151,.074,"teal")
    torus("Ochre foot rim",(0,0,.056),.143,.012,"marigold")
    rod("Varnished spindle",(0,0,.06),(0,0,.45),.023,"bamboo")
    for i, tone in enumerate(("vermilion","marigold","turquoise","milk")):
        a = i*math.pi/2
        def v(x,y,z):
            return (x*math.cos(a)-z*math.sin(a),y,.42+x*math.sin(a)+z*math.cos(a))
        verts = [v(0,-.035,0),v(.177,-.005,.15),v(.045,.036,.21),v(-.027,-.055,.14),v(.042,-.065,.087)]
        obj = panel("Folded vane",verts,[(0,1,4),(4,1,2),(4,2,3),(0,4,3)],tone)
        mod=obj.modifiers.new("Folded paper edge","SOLIDIFY")
        mod.thickness=.006
        bpy.context.view_layer.objects.active=obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    tube("Brass boss",(0,-.081,.42),.042,.052,"marigold",(0,1,0))


def cat():
    ball("Pear shaped body",(0,.01,.185),(.155,.13,.182),"glaze")
    ball("Porcelain head",(0,-.008,.383),(.148,.117,.121),"glaze")
    for s in (-1,1):
        x=s*.094
        pts=[(x-s*.058,-.056,.436),(x+s*.049,-.056,.433),(x+s*.032,-.038,.553),
             (x-s*.05,.052,.43),(x+s*.047,.04,.428),(x+s*.028,.042,.549)]
        panel("Glazed pointed ear",pts,[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)],"glaze")
        panel("Coral inner ear",[(x-s*.034,-.058,.444),(x+s*.032,-.058,.442),(x+s*.019,-.05,.519)],[(0,1,2),(2,1,0)],"vermilion")
        ball("Painted eye",(s*.06,-.113,.392),(.011,.009,.015),"charcoal",12,8)
        ball("Cheek",(s*.095,-.093,.362),(.023,.009,.011),"vermilion",12,8)
        ball("Hind paw",(s*.079,-.082,.048),(.064,.071,.038),"glaze",14,8)
    ball("Nose",(0,-.127,.372),(.018,.012,.011),"vermilion",12,8)
    torus("Bell collar",(0,-.002,.284),.106,.013,"vermilion")
    ball("Brass bell",(0,-.113,.265),(.024,.019,.026),"marigold")
    arm=ball("Raised foreleg",(-.146,-.006,.301),(.055,.054,.114),"glaze")
    arm.rotation_euler.y=-.25
    ball("Raised lucky paw",(-.161,-.041,.408),(.054,.056,.053),"glaze")
    ball("Holding arm",(.119,-.083,.168),(.052,.053,.078),"glaze")
    ball("Old coin",(.038,-.121,.155),(.080,.018,.094),"marigold")
    box("Coin slot",(.039,-.141,.155),(.032,.007,.031),"copper",.002)


def kettle():
    lathe("Enamel belly",[(.004,.103),(.02,.139),(.10,.168),(.19,.163),(.237,.117),(.249,.110)],"marigold")
    torus("Foot",(0,0,.021),.135,.008,"charcoal")
    lathe("Lid",[(.242,.116),(.25,.126),(.27,.112),(.287,.04)],"turquoise")
    ball("Bakelite knob",(0,0,.302),(.035,.033,.029),"charcoal")
    points=[(-.13,0,.125),(-.18,0,.154),(-.208,0,.207),(-.242,0,.229)]
    for j in range(len(points)-1):
        rod("Flared spout",points[j],points[j+1],(.05,.041,.038)[j],"marigold",18)
    d=Vector(points[-1])-Vector(points[-2])
    tube("Open spout",Vector(points[-1])+d.normalized()*.002,.029,.003,"charcoal",d)
    for i in range(16):
        a,b=i*math.pi/16,(i+1)*math.pi/16
        rod("Carry arch",(.13*math.cos(a),.034,.213+.222*math.sin(a)),(.13*math.cos(b),.034,.213+.222*math.sin(b)),
            .016 if 4<=i<=11 else .009,"charcoal" if 4<=i<=11 else "copper",8)
    torus("Enamel sea band",(0,0,.162),.165,.008,"turquoise")


def clock():
    for s in (-1,1):
        rod("Sloping foot",(s*.111,0,.02),(s*.076,0,.11),.019,"copper")
        rod("Bell mounting",(s*.068,0,.33),(s*.114,0,.396),.014,"copper")
        bell=ball("Twin bell",(s*.115,0,.397),(.074,.052,.045),"marigold")
        bell.rotation_euler.y=s*.53
    tube("Coral clock case",(0,0,.216),.16,.105,"vermilion",(0,1,0),32)
    tube("Clock dial",(0,-.06,.216),.142,.018,"milk",(0,1,0),32)
    torus("Polished bezel",(0,-.073,.216),.147,.009,"marigold",(0,1,0),32)
    for i in range(12):
        a=i*math.tau/12; x,z=math.sin(a),math.cos(a)
        rod("Minute paint",(x*.113,-.072,.216+z*.113),(x*.127,-.072,.216+z*.127),.0048,"teal",8)
    rod("Hour hand",(0,-.081,.216),(-.059,-.081,.249),.009,"charcoal")
    rod("Minute hand",(0,-.082,.216),(.065,-.082,.293),.006,"charcoal")
    tube("Hand nut",(0,-.084,.216),.012,.012,"vermilion",(0,1,0),12)
    rod("Alarm hammer",(0,0,.363),(0,0,.419),.009,"copper")
    rod("Hammer head",(-.024,0,.416),(.024,0,.416),.014,"charcoal")


def basket():
    # The tapered, open slats leave the inside visible from the player's elevated camera.
    box("Bottom", (0,0,.03), (1.14,.82,.06), "bamboo",.022)
    for x in (-.535,.535):
        for y in (-.37,.37):
            rod("Corner post",(x*.92,y*.91,.025),(x*1.06,y*1.12,.48),.033,"copper")
    for k in range(5):
        z=.078+k*.089
        w=1.07+k*.023; d=.74+k*.021
        for s in (-1,1):
            box("Long split cane",(0,s*d*.50,z),(w,.032,.068),"bamboo",.012)
            box("Short split cane",(s*w*.50,0,z),(.032,d,.068),"bamboo",.012)
    for s in (-1,1):
        box("Painted long rim",(0,s*.431,.489),(1.23,.075,.067),"turquoise",.020)
        box("Painted short rim",(s*.58,0,.489),(.075,.88,.067),"turquoise",.020)
        for x in (-.40,.40):
            box("Woven tie",(x,s*.435,.488),(.066,.081,.074),"milk",.014)
    for i in range(3):
        tube("Trade token",(i*.15-.12,(-1)**i*.084,.086+i*.002),.089,.036,"marigold",vertices=20)
        torus("Coin border",(i*.15-.12,(-1)**i*.084,.105+i*.002),.068,.004,"copper")


def vertex_bounds(parts):
    bpy.context.view_layer.update()
    points=[obj.matrix_world @ vert.co for obj in parts for vert in obj.data.vertices]
    return (Vector(tuple(min(p[i] for p in points) for i in range(3))),
            Vector(tuple(max(p[i] for p in points) for i in range(3))))


def export(name, make):
    p0.reset(name)
    make()
    low,high=vertex_bounds(p0.PARTS)
    shift=Vector((-(high.x+low.x)/2,-(high.y+low.y)/2,-low.z))
    for obj in p0.ROOT.children: obj.location+=shift
    low,high=vertex_bounds(p0.PARTS)
    bpy.ops.wm.save_as_mainfile(filepath=str(source/(name+".blend")),compress=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in p0.PARTS: obj.select_set(True)
    bpy.context.view_layer.objects.active=p0.PARTS[0]
    bpy.ops.object.join()
    piece=bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    piece.name=name+"_Mesh"
    bpy.ops.object.select_all(action="SELECT")
    fbx=source/(name+".fbx")
    bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={"MESH","EMPTY"},
        global_scale=1,apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",axis_forward="-Z",axis_up="Y",
        mesh_smooth_type="FACE",add_leaf_bones=False,bake_anim=False)
    p0.RUNTIME.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(fbx,p0.RUNTIME/fbx.name)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    meshes=[obj for obj in bpy.context.scene.objects if obj.type=="MESH"]
    assert len(meshes)==1
    low2,high2=vertex_bounds(meshes)
    assert (low2-low).length<.001 and (high2-high).length<.001,(name,tuple(low2-low),tuple(high2-high))
    meshes[0].data.calc_loop_triangles()
    return dict(id=name,size_XYZ_m=[round(n,4) for n in high2-low2],triangles=len(meshes[0].data.loop_triangles),
                materials=sorted(m.name for m in meshes[0].data.materials),blendSHA256=p0.sha256(source/(name+".blend")),
                fbxSHA256=p0.sha256(fbx),runtimeSHA256=p0.sha256(p0.RUNTIME/fbx.name))


def render_sheet():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for index,name in enumerate(("tin_pinwheel","lucky_cat","enamel_kettle","alarm_clock","buyback_basket")):
        before=set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(source/(name+".fbx")))
        fresh=set(bpy.context.scene.objects)-before
        root=next(o for o in fresh if o.parent is None)
        root.location.x=(-2.20+index*.97) if index<4 else 2.03
        root.rotation_euler.z+=math.radians(-10 if index==2 else 7)
    scene=bpy.context.scene
    p0.lighting_and_camera(Vector((-2.6,-.50,0)),Vector((2.80,.55,.71)))
    camera=scene.camera
    camera.location=(.45,-6.6,2.5)
    camera.rotation_euler=(Vector((.05,0,.24))-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.type="ORTHO"; camera.data.ortho_scale=5.73
    scene.render.resolution_x=1220;scene.render.resolution_y=330
    scene.cycles.samples=12
    scene.render.filepath=str(source/"market-props.png")
    bpy.ops.render.render(write_still=True)


if __name__=="__main__" and "--sheet" in sys.argv:
    render_sheet()
elif __name__=="__main__":
    assets=[export(name,fn) for name,fn in (("tin_pinwheel",pinwheel),("lucky_cat",cat),("enamel_kettle",kettle),
                                           ("alarm_clock",clock),("buyback_basket",basket))]
    (source/"assets.json").write_text(json.dumps(dict(blender=bpy.app.version_string,assets=assets),indent=2)+"\n",encoding="utf-8")
    render_sheet()
    print("MARKET_ASSETS_OK",len(assets))
