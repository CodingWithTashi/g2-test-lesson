"""Builds every 3D model. Run: blender -b -P art/build_assets.py
Units are metres. Blender axes: X right, Y forward, Z up. Car origin: ground under the middle of the rear axle."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "G2", "Resources", "Models")
COL = dict(paint=(.35, .42, .48), glass=(.08, .1, .12), dark=(.05, .05, .055), tyre=(.03, .03, .03), rim=(.55, .56, .58), lampw=(.9, .9, .85), lampr=(.55, .04, .04),
           dash=(.09, .095, .1), trim=(.17, .175, .18), cloth=(.22, .22, .23), headliner=(.55, .55, .53), wall=(.6, .45, .36), roof=(.2, .19, .2), window=(.16, .2, .24), door=(.3, .12, .1), white=(.85, .85, .83), leaf=(.16, .28, .1), bark=(.2, .15, .1))

def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n):
    m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.diffuse_color = (*COL[n], 1); return m
def obj(name, bm, m, smooth=False, bevel=0.0):
    me = bpy.data.meshes.new(name); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); me.materials.append(mat(m))
    if bevel: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 2; b.limit_method = "ANGLE"
    if smooth:
        for p in me.polygons: p.use_smooth = True
        if hasattr(me, "use_auto_smooth"): me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(35)
        o.modifiers.new("w", "WEIGHTED_NORMAL").keep_sharp = True
    return o
def box(name, c, s, m, bevel=0.0, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if rot: bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.radians(rot[1]), 3, rot[0]), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return obj(name, bm, m, bevel > 0, bevel)
def beam(name, a, b, w, h, m):
    """A bar from a to b: pillars and rails."""
    a, b = Vector(a), Vector(b); d = b - a; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(w, h, d.length), verts=bm.verts)
    q = d.to_track_quat("Z", "Y"); bmesh.ops.rotate(bm, matrix=q.to_matrix(), verts=bm.verts); bmesh.ops.translate(bm, vec=(a + b) / 2, verts=bm.verts); return obj(name, bm, m, True, .008)
def cyl(name, c, r, d, m, axis="X", seg=24, r2=None):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=d)
    if axis != "Z": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "Y" if axis == "X" else "X"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); o = obj(name, bm, m, True); return o
def loft(name, rings, m, caps=True, smooth=True):
    bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in rings]; n = len(rings[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if caps: bm.faces.new(vs[0]); bm.faces.new(vs[-1])
    return obj(name, bm, m, smooth)
def section(y, z0, z1, w, tuck=.06, crown=.03):
    """Cross-section of the body at y: bottom z0, top z1, half width w."""
    s = [(w * .86, z0), (w, z0 + .12), (w, z0 + (z1 - z0) * .62), (w - tuck * .5, z1 - .06), (w - tuck * 1.6, z1), (w * .4, z1 + crown)]
    return [(x, y, z) for x, z in s] + [(-x, y, z) for x, z in reversed(s)]

def sedan():
    st = [(-.95, .34, .86, .74), (-.90, .28, .95, .82), (-.55, .2, .99, .885), (.2, .18, .98, .9), (1.4, .18, .95, .9), (2.2, .18, .93, .9), (2.75, .19, .87, .895), (3.3, .2, .77, .86), (3.58, .24, .66, .77), (3.65, .32, .56, .68)]
    loft("body", [section(*s) for s in st], "paint")
    def gh(y, w, z): return [(w, y, z), (-w, y, z)]
    base = [(-.42, .74, .985), (.05, .78, .97), (1.6, .78, .95), (2.28, .70, .93)]; top = [(.12, .56, 1.38), (.45, .6, 1.43), (1.15, .61, 1.44), (1.52, .57, 1.39)]
    bm = bmesh.new(); L = [[bm.verts.new((s * w, y, z)) for (y, w, z) in base] for s in (1, -1)]; T = [[bm.verts.new((s * w, y, z)) for (y, w, z) in top] for s in (1, -1)]
    for k in range(2):
        for i in range(3): bm.faces.new((L[k][i], L[k][i + 1], T[k][i + 1], T[k][i]))
    bm.faces.new((L[0][0], L[1][0], T[1][0], T[0][0])); bm.faces.new((L[0][3], L[1][3], T[1][3], T[0][3])); obj("greenhouse", bm, "glass")
    bm = bmesh.new(); a = [bm.verts.new((w, y, z + .012)) for y, w, z in top]; b = [bm.verts.new((-w, y, z + .012)) for y, w, z in top]; c = [bm.verts.new((0, y, z + .04)) for y, w, z in top]
    for i in range(3): bm.faces.new((a[i], a[i + 1], c[i + 1], c[i])); bm.faces.new((c[i], c[i + 1], b[i + 1], b[i]))
    obj("roof", bm, "paint", True)
    for s in (1, -1):
        for (y, w, z), (y2, w2, z2) in ((base[0], top[0]), (base[3], top[3])): beam("pillar", (s * w, y, z), (s * w2, y2, z2 + .01), .07, .05, "paint")
        beam("bpillar", (s * .785, .82, .96), (s * .612, .82, 1.43), .03, .07, "dark"); beam("rail", (s * .565, .12, 1.39), (s * .575, 1.52, 1.4), .05, .05, "paint")
        for y in (0, 2.7):
            cyl("tyre", (s * .79, y, .315), .315, .2, "tyre"); cyl("rim", (s * .89, y, .315), .2, .03, "rim", seg=10); cyl("arch", (s * .80, y, .33), .37, .19, "dark")
        box("lamp", (s * .62, 3.52, .62), (.26, .16, .1), "lampw", .02); box("tail", (s * .66, -.92, .8), (.26, .06, .12), "lampr", .015); box("mirror", (s * .98, 1.95, .95), (.2, .1, .13), "paint", .03)
    box("grille", (0, 3.63, .47), (.8, .06, .12), "dark", .01); box("bumper", (0, -.95, .42), (1.3, .06, .12), "dark", .01); box("plate", (0, -.985, .62), (.3, .01, .15), "white")

def cabin():
    """What the driver sees. The seat is on the left. The openings are true glass openings, so pillars really hide things."""
    st = [(2.2, .5, .925, .84), (2.75, .5, .87, .84), (3.3, .5, .77, .8), (3.58, .5, .66, .72)]; loft("hood", [section(*s) for s in st], "paint")
    loft("dash", [[(-.80, 1.98, .62), (.80, 1.98, .62), (.80, 2.02, .90), (-.80, 2.02, .90)], [(-.80, 2.10, .62), (.80, 2.10, .62), (.80, 2.12, .945), (-.80, 2.12, .945)], [(-.76, 2.30, .62), (.76, 2.30, .62), (.76, 2.30, .925), (-.76, 2.30, .925)]], "dash", smooth=False)
    box("binnacle", (-.37, 1.995, .945), (.34, .13, .05), "dash", .02); box("stack", (.02, 1.97, .79), (.26, .05, .2), "trim", .01); box("console", (.02, 1.4, .5), (.22, 1.1, .3), "trim", .03); box("shifter", (.02, 1.62, .69), (.05, .05, .1), "dark", .015)
    for s in (1, -1):
        beam("apillar", (s * .75, 2.30, .92), (s * .57, 1.50, 1.385), .055, .10, "headliner"); beam("bpillar", (s * .80, .80, .55), (s * .60, .80, 1.40), .06, .15, "trim"); beam("cpillar", (s * .74, -.40, .95), (s * .57, .14, 1.36), .07, .26, "headliner")
        beam("rail", (s * .59, 1.52, 1.395), (s * .58, .12, 1.375), .06, .05, "headliner")
        box("doorf", (s * .845, 1.55, .67), (.09, 1.5, .52), "trim", .03); box("doorr", (s * .845, .2, .68), (.09, 1.2, .54), "trim", .03)
        box("arm", (s * .77, 1.35, .7), (.09, .5, .05), "dash", .02); x = s * .37
        if s > 0: box("seat", (x, 1.02, .82), (.46, .14, .62), "cloth", .05, ("X", 12)); box("rest", (x, .93, 1.2), (.24, .09, .16), "cloth", .03)
        box("rearrest", (s * .3, .02, 1.02), (.24, .09, .14), "cloth", .03)
    box("rearseat", (0, .05, .74), (1.3, .16, .5), "cloth", .05); box("shelf", (0, -.24, .94), (1.4, .5, .03), "dash")
    bm = bmesh.new(); g = [(.14, .57, 1.385), (.45, .6, 1.415), (1.15, .6, 1.42), (1.52, .57, 1.39)]; a = [bm.verts.new((w, y, z)) for y, w, z in g]; b = [bm.verts.new((-w, y, z)) for y, w, z in g]
    for i in range(3): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    obj("roofliner", bm, "headliner"); beam("header", (-.57, 1.52, 1.39), (.57, 1.52, 1.39), .05, .05, "headliner")
    cyl("mirrorstem", (-.02, 1.70, 1.385), .010, .07, "dark", "Z", 8)
    for s in (1, -1): box("mirrorcase", (s * .98, 1.985, .93), (.225, .07, .165), "paint", .03)

def wheel():
    """Steering wheel, centred on the origin, facing the driver (-Y)."""
    bpy.ops.mesh.primitive_torus_add(major_radius=.18, minor_radius=.0155, major_segments=40, minor_segments=10, rotation=(math.pi / 2, 0, 0)); o = bpy.context.object; o.name = "rim"; o.data.materials.append(mat("dark"))
    for p in o.data.polygons: p.use_smooth = True
    box("hub", (0, .01, 0), (.15, .05, .11), "trim", .025)
    for s in (1, -1): box("spoke", (s * .12, .01, .0), (.12, .022, .035), "trim", .008)
    box("spokeb", (0, .01, -.11), (.04, .022, .13), "trim", .008); box("mark", (0, -.012, .18), (.022, .014, .034), "white")

def house(brick2):
    w, d, h = (9, 9, 5.4) if brick2 else (11, 8.5, 3.2)
    box("wall", (0, 0, h / 2), (w, d, h), "wall"); e = .5; r = h + 2.4
    bm = bmesh.new(); p = [bm.verts.new(v) for v in ((-w/2-e, -d/2-e, h), (w/2+e, -d/2-e, h), (w/2+e, d/2+e, h), (-w/2-e, d/2+e, h), (-w/2+2.2, 0, r), (w/2-2.2, 0, r))]
    for f in ((0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (3, 2, 1, 0)): bm.faces.new([p[i] for i in f])
    obj("roof", bm, "roof"); y = -d / 2 - .03
    box("door", (.4, y, 1.1), (1, .08, 2.1), "door"); box("step", (.4, y - .5, .12), (1.8, 1.1, .24), "white")
    for x in ([-2.6, 2.7] if brick2 else [-3.4, 3.3]):
        for z in ([1.6, 4.1] if brick2 else [1.7]): box("frame", (x, y + .01, z), (1.9, .06, 1.5), "white"); box("win", (x, y - .02, z), (1.7, .06, 1.3), "window")

def tree(k):
    cyl("trunk", (0, 0, 1.3), .16, 2.6, "bark", "Z", 8, .1)
    for i, (x, y, z, r) in enumerate([(0, 0, 4.0, 1.7), (.8, .4, 3.4, 1.15), (-.8, -.2, 3.5, 1.2), (.1, -.8, 3.2, 1.0), (0, .3, 5.0, 1.1)] if k else [(0, 0, 3.1, 1.3), (.3, .3, 4.0, 1.0), (-.2, -.2, 4.8, .65)]):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
        for v in bm.verts: v.co *= 1 + .13 * math.sin(7 * v.co.x + 5 * v.co.y * (i + 1) + 6 * v.co.z)
        bmesh.ops.translate(bm, vec=(x, y, z), verts=bm.verts); obj("leaf", bm, "leaf", True)

for name, fn in dict(sedan=sedan, cabin=cabin, wheel=wheel, house1=lambda: house(True), house2=lambda: house(False), tree1=lambda: tree(1), tree2=lambda: tree(0)).items():
    reset(); fn()
    # one mesh per material keeps draw calls low
    for m in list(bpy.data.materials):
        group = [o for o in bpy.data.objects if o.type == "MESH" and o.data.materials and o.data.materials[0] == m]
        if not group: continue
        bpy.ops.object.select_all(action="DESELECT")
        for o in group: o.select_set(True)
        bpy.context.view_layer.objects.active = group[0]; bpy.ops.object.convert(target="MESH")
        if len(group) > 1: bpy.ops.object.join()
        bpy.context.object.name = m.name
    if os.environ.get("G2_PREVIEW"):
        s = bpy.context.scene; s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.show_cavity = True; s.render.resolution_x, s.render.resolution_y = 640, 360
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam); s.camera = cam; cam.data.clip_start = .02
        if name == "cabin": cam.location = (-.37, 1.25, 1.18); cam.data.angle = math.radians(98); cam.rotation_euler = (math.radians(86), 0, 0)
        else:
            k = dict(sedan=1, wheel=.12).get(name, 2.6); c = Vector((0, 1.3 if name == "sedan" else 0, .7 * k if k != .12 else 0)); cam.location = c + Vector((4.6 * k, 5 * k if name == "sedan" else -5 * k, 2.2 * k)); cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = os.path.join(os.environ["G2_PREVIEW"], name + ".png"); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(cam)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, use_mesh_modifiers=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", add_leaf_bones=False)
    print("built", name, sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"))
