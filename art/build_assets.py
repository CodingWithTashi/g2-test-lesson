"""Builds every 3D model. Run: blender -b -P art/build_assets.py   (add "-- sedan cabin" to build only some)
Units are metres. Blender axes: X right, Y forward, Z up. Car origin: ground under the middle of the rear axle.
Object names become material names in the game. UVs are in metres, so one texture scale fits everything."""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "G2", "Resources", "Models"); PREVIEW = os.environ.get("G2_PREVIEW")
COL = dict(paint=(.16, .25, .34), glass=(.03, .035, .04), dark=(.03, .03, .033), tyre=(.025, .025, .025), rim=(.6, .61, .63), chrome=(.75, .75, .76), lampw=(.9, .9, .87), lampr=(.5, .02, .02), plate=(.85, .85, .83), dash=(.05, .052, .056), trim=(.13, .135, .14), satin=(.42, .43, .45), cloth=(.16, .165, .175), headliner=(.6, .59, .56), screen=(.03, .05, .08),
           brick=(.45, .22, .16), siding=(.75, .74, .7), shingles=(.22, .21, .2), window=(.1, .14, .18), door=(.3, .07, .06), white=(.85, .85, .83), garage=(.78, .77, .73), stone=(.55, .54, .5), leaf=(.16, .28, .08), bark=(.2, .15, .1), lamp=(1, .9, .7))

LO = False      # True while building the light copy shown far away
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n): m = bpy.data.materials.get(n) or bpy.data.materials.new(n); m.diffuse_color = (*COL[n], 1); return m
def finish(o, angle=35, weighted=True):
    me = o.data
    for p in me.polygons: p.use_smooth = True
    if hasattr(me, "use_auto_smooth"): me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(angle)
    return o
def obj(name, bm, m=None, smooth=35, bevel=0.0, sub=0, seg=2):
    me = bpy.data.meshes.new(name); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    if m: me.materials.append(mat(m))
    if bevel: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "ANGLE"
    if LO is True: sub = min(sub, 1); smooth = smooth and 60
    if sub: s = o.modifiers.new("s", "SUBSURF"); s.levels = s.render_levels = sub
    return finish(o, smooth) if smooth else o
def box(name, c, s, m, bevel=0.0, rot=None, sub=0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if rot: bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.radians(rot[1]), 3, rot[0]), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return obj(name, bm, m, 40, 0 if LO else bevel, sub)
def pillow(name, c, s, m, rot=None, soft=.35):
    """A soft block: cushions, mirror housings and hubs."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(s) * soft, segments=1, affect="EDGES")
    if rot: bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.radians(rot[1]), 3, rot[0]), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return obj(name, bm, m, 60, 0, 2)
def tube(name, pts, radii, m, seg=10, flat=1.0, up=(0, 0, 1)):
    """A bent bar with an oval section: pillars, rails, branches."""
    if LO is True: return
    pts = [Vector(p) for p in pts]; bm = bmesh.new(); rings = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); s = d.cross(Vector(up)); s = s.normalized() if s.length > 1e-4 else Vector((1, 0, 0)); t = d.cross(s); r = radii[i] if isinstance(radii, (list, tuple)) else radii
        rings.append([bm.verts.new(p + s * math.cos(a) * r + t * math.sin(a) * r * flat) for a in (2 * math.pi * k / seg for k in range(seg))])
    for a, b in zip(rings, rings[1:]):
        for k in range(seg): bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1]); return obj(name, bm, m, 60)
def cyl(name, c, r, d, m, axis="X", seg=28, r2=None, bevel=0.0):
    if LO: seg = min(seg, 16); bevel = 0
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=d)
    if axis != "Z": bmesh.ops.rotate(bm, matrix=Matrix.Rotation(math.pi / 2, 3, "Y" if axis == "X" else "X"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return obj(name, bm, m, 40, bevel)
def apply(o): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target="MESH"); return o

def grid(name, rows, pick, sub=2, crease=(), mirror=True, closed=False, face=None):
    """A smooth skin from rows of half-section points. pick(row, ring) names the material of each face."""
    bm = bmesh.new(); V = []
    for r in rows:
        half = [bm.verts.new(p) for p in r]; V.append(half + ([bm.verts.new((-p[0], p[1], p[2])) for p in reversed(r[:-1])] if mirror else []))
    n = len(rows[0]); names = sorted({pick(i, j) for i in range(len(rows) - 1) for j in range(n - 1)}); full = len(V[0]); cr = bm.edges.layers.float.new("crease_edge") if crease else None
    for i in range(len(rows) - 1):
        for j in range(full - 1): f = bm.faces.new((V[i][j], V[i][j + 1], V[i + 1][j + 1], V[i + 1][j])); f.material_index = names.index(pick(i, j if j < n - 1 else full - 2 - j))
    if closed:
        for i in range(len(rows) - 1): bm.faces.new((V[i][-1], V[i][0], V[i + 1][0], V[i + 1][-1])).material_index = names.index("dark")
    for end in (V[0], V[-1]): bm.faces.new(end).material_index = names.index("paint" if closed else pick(0, 0))
    if crease:
        ring = {v: (i, j if j < n else full - 1 - j) for i, r in enumerate(V) for j, v in enumerate(r)}
        for e in bm.edges:
            a, b = (ring[v] for v in e.verts)
            for (kind, idx, w) in crease:
                if kind == "ring" and a[1] == b[1] == idx or kind == "row" and a[0] == b[0] == idx: e[cr] = w
    o = obj(name, bm, None, 50, 0, sub)
    for m in names: o.data.materials.append(mat(m))
    if face and sum((p.normal.dot(Vector(face)) for p in o.data.polygons)) < 0: o.data.flip_normals()      # an open sheet has no outside, so say which way it looks
    return o

def car(kind):
    tall = {"sedan": 0, "suv": .17, "hatch": .05}[kind]; lift = .05 if kind == "suv" else 0; roof = 1.445 + tall
    # y, half width, sill z, mid z, belt z, then the top: (rail half width, rail z, roof z) or None for hood and trunk
    back = {"sedan": [(-.95, .70, .34, .60, .84, None, .86), (-.91, .80, .27, .58, .93, None, .965), (-.70, .865, .22, .56, .985, None, 1.03), (-.44, .885, .20, .55, .99, None, 1.045), (.16, .895, .19, .55, .975, (.575, roof - .045, roof - .02))],
            "suv": [(-.95, .74, .36, .62, .92, None, .95), (-.92, .83, .29, .60, 1.00, None, 1.04), (-.84, .865, .26, .58, 1.04, None, 1.07), (-.62, .885, .25, .57, 1.04, (.60, roof - .06, roof - .03)), (.16, .895, .24, .57, 1.01, (.63, roof - .04, roof))],
            "hatch": [(-.80, .72, .34, .60, .88, None, .90), (-.77, .81, .27, .58, .96, None, 1.00), (-.70, .855, .23, .56, 1.0, None, 1.04), (-.28, .885, .20, .55, .99, (.57, roof - .07, roof - .04)), (.16, .895, .19, .55, .975, (.60, roof - .045, roof - .01))]}[kind]
    b = .02 * (kind == "suv"); rows = back + [(.77, .90, .19 + lift, .55, .962 + b, (.615, roof - .035, roof)), (.782, .90, .19 + lift, .55, .962 + b, (.615, roof - .035, roof)), (.85, .90, .19 + lift, .55, .96 + b, (.615, roof - .035, roof)), (1.25, .90, .19 + lift, .55, .952 + b, (.61, roof - .04, roof - .004)), (1.55, .90, .19 + lift, .55, .946 + b, (.585, roof - .065, roof - .035)),
            (2.26, .90, .19 + lift, .55, .925 + b, None, .975 + b), (2.34, .90, .19 + lift, .55, .92 + b, None, .97 + b), (2.75, .90, .20 + lift, .55, .885 + b, None, .945 + b), (3.15, .88, .21 + lift, .54, .83 + b, None, .885 + b), (3.45, .835, .23 + lift, .50, .74 + b, None, .785 + b), (3.60, .76, .27 + lift, .47, .655 + b, None, .685 + b), (3.66, .66, .34 + lift, .46, .58 + b, None, .60 + b)]
    w = []
    for r in rows:
        y, hw, z0, zm, zb = r[:5]; lo = [(hw * .80, y, z0), (hw * .965, y, z0 + .05), (hw, y, zm), (hw * .985, y, zb - .05), (hw * .945, y, zb)]
        if r[5]: rw, rz, top = r[5]; lo += [(rw + .035, y, rz - .03), (rw - .03, y, rz + .012), (rw * .5, y, top - .004), (0, y, top)]
        else: h = r[6]; lo += [(hw * .84, y, zb + (h - zb) * .5), (hw * .72, y, zb + (h - zb) * .78), (hw * .38, y, h - .004), (0, y, h)]
        w.append(lo)
    rear = {"sedan": 3, "suv": 2, "hatch": 2}[kind]; side0 = {"sedan": 4, "suv": 3, "hatch": 3}[kind]; A = len(back) + 4
    def pick(i, j):
        if j in (6, 7) and (i == A or i == rear): return "glass"
        if j == 4 and side0 <= i <= A: return "dark" if i in (len(back), len(back) + 1) else "glass"
        if j in (0,): return "dark"
        if i == len(back) and j in (1, 2, 3): return "dark"
        if j == 3 and len(rows) - 4 <= i <= len(rows) - 3: return "lampw"
        if j == 3 and i <= 1: return "lampr"
        return "paint"
    o = grid("body", w, pick, 2, [("ring", 4, .55), ("ring", 1, .3), ("row", rear, .35), ("row", A + 1, .4), ("row", len(back), 1), ("row", len(back) + 1, 1)], closed=True); apply(o)
    for s in (1, -1):
        for y in (0, 2.7):
            c = cyl("cut", (s * .951, y + .0013, .3307 + lift * .6), .375 + lift * .4, .6213, "dark", seg=35); bm = o.modifiers.new("c", "BOOLEAN"); bm.object = c; bm.operation = "DIFFERENCE"; bm.solver = "EXACT"; bm.material_mode = "TRANSFER"; apply(o); bpy.data.objects.remove(c)
    finish(o, 32)
    for s in (1, -1):
        for y in (0, 2.7):
            R = .325 + lift * .3; cyl("tyre", (s * .80, y, R), R, .205, "tyre", bevel=.022, seg=40); cyl("well", (s * .893, y, R), R * .69, .024, "dark", seg=32)
            bm = bmesh.new(); bmesh.ops.create_circle(bm, segments=40, radius=R * .70)
            outer = obj("rim", bm, "rim", 0); bpy.data.objects.remove(outer); ring = [(s * .902, y + math.cos(a) * R * .685, R + math.sin(a) * R * .685) for a in (2 * math.pi * k / 30 for k in range(31))]; tube("rim", ring, .0125, "rim", 6, up=(1, 0, 0))
            for k in range(5):
                a = 2 * math.pi * k / 5 + .3
                for da in (-.13, .13): tube("rim", [(s * .912, y + math.cos(a) * .045, R + math.sin(a) * .045), (s * .906, y + math.cos(a + da) * R * .67, R + math.sin(a + da) * R * .67)], [.017, .012], "rim", 6, up=(1, 0, 0))
            cyl("rim", (s * .910, y, R), .05, .02, "rim", seg=20, bevel=.006)
        pillow("mirror", (s * .985, 1.985, .955 + b), (.215, .11, .145), "paint", soft=.3); box("stalk", (s * .875, 2.02, .925 + b), (.1, .05, .03), "dark", .008)
        for y in (1.02, .02): pillow("handle", (s * .898, y, .845 + b), (.022, .17, .028), "paint")
        tube("belt", [(s * .862, 2.16, .944 + b), (s * .862, 1.2, .965 + b), (s * .858, .2, .985 + b * 1.7)], .008, "chrome", 6)
    F = rows[-1][0]; B = rows[0][0]; box("grille", (0, F - .02, .50 + lift), (.70, .10, .10), "dark", .012); box("grille", (0, F - .03, .35 + lift), (.9, .12, .07), "dark", .012)
    for k in range(3): box("slat", (0, F + .031, .468 + lift + k * .032), (.62, .006, .006), "chrome")
    for s in (1, -1): box("fog", (s * .58, F - .045, .35 + lift), (.14, .05, .05), "lampw", .01)
    box("bumper", (0, B + .01, .36 + lift), (1.15, .06, .12), "dark", .015); box("plate", (0, B - .012, .70), (.31, .012, .155), "plate", .004); box("platef", (0, F + .034, .40 + lift), (.31, .01, .1), "plate", .004)
    if kind == "suv": [tube("rack", [(s * .60, 1.35, roof + .01), (s * .61, .8, roof + .04), (s * .60, -.3, roof + .005)], .014, "dark", 6) for s in (1, -1)]
    for o2 in bpy.data.objects:                     # thin floor so nobody sees through the car
        pass
    box("floor", (0, 1.35, .24 + lift), (1.5, 4.2, .04), "dark")

def cabin():
    """What the driver sees. The seat is on the left. Window openings are real, so pillars really hide things."""
    rows = [[(x, y, z) for x, z in ((.86, .80), (.885, .90), (.80, .925), (.55, .955), (.28, .968), (0, .972))] for y in (2.34,)]
    hood = []
    for y, hw, z in ((2.34, .89, .97), (2.75, .885, .935), (3.15, .865, .875), (3.45, .82, .775), (3.60, .74, .67)): hood.append([(hw * .99, y, z - .13), (hw * .95, y, z - .045), (hw * .80, y, z - .018), (hw * .55, y, z - .004), (hw * .50, y, z + .004), (0, y, z + .008)])
    grid("hood", hood, lambda i, j: "paint", 2, [("ring", 1, .3)]); tube("wiper", [(-.66, 2.31, .955), (-.30, 2.335, .985), (.12, 2.34, .99)], .007, "dark", 6); tube("wiper", [(.02, 2.31, .965), (.40, 2.33, .985), (.70, 2.32, .965)], .007, "dark", 6)
    # Dashboard: a profile swept across the car, raised into a hood over the instruments.
    prof = [(2.36, .90), (2.24, .945), (2.10, .958), (1.985, .950), (1.935, .922), (1.925, .885), (1.945, .860), (1.94, .80), (1.955, .74), (2.0, .64), (2.06, .45)]; xs = [-.86, -.82, -.63, -.585, -.50, -.37, -.24, -.155, -.11, .02, .15, .35, .60, .82, .86]; rows = []
    for x in xs:
        h = {-.50: .25, -.37: .3, -.24: .25}.get(x, 0); rows.append([(x, y - (.055 * h if 2 <= k <= 4 else 0) + (.045 * h if k in (5, 6) else 0), z + (.042 * h if 2 <= k <= 3 else .034 * h if k == 4 else 0)) for k, (y, z) in enumerate(prof)])
    grid("dashpad", rows, lambda i, j: "satin" if j == 6 and not 2 <= i <= 7 else "trim" if j >= 7 else "dash", 2, [("ring", 6, .5), ("ring", 7, .5)], mirror=False)
    pillow("cluster", (-.37, 1.895, .985), (.345, .030, .118), "dark", ("X", -14), .3); pillow("clusterfoot", (-.37, 1.95, .935), (.26, .12, .05), "dash")
    pillow("tablet", (.03, 1.915, .925), (.285, .022, .165), "dark", ("X", -8), .3); box("screen", (.03, 1.9015, .927), (.262, .004, .142), "screen", 0, ("X", -8))
    for x, w in ((-.72, .13), (.03, .24), (.70, .15)):
        box("vent", (x, 1.932, .822), (w, .03, .05), "dark", .008)
        for k in range(3): box("slat", (x, 1.916, .806 + k * .016), (w - .016, .012, .0035), "satin")
    for k in range(3): cyl("knob", (-.045 + k * .075, 1.925, .755), .021, .03, "satin", "Y", 20, bevel=.004)
    box("glove", (.50, 1.938, .70), (.44, .006, .006), "dark"); box("console", (.02, 1.45, .50), (.24, 1.05, .30), "trim", .03); pillow("armrest", (.02, 1.02, .70), (.19, .40, .09), "cloth"); box("gate", (.02, 1.60, .655), (.13, .22, .012), "dark", .004); pillow("shift", (.02, 1.63, .745), (.045, .055, .085), "trim"); cyl("shiftrod", (.02, 1.63, .69), .009, .08, "chrome", "Z", 10)
    for y in (1.36, 1.27): cyl("cup", (.02, y, .652), .038, .01, "dark", "Z", 24)
    for s in (1, -1):
        tube("apillar", [(s * .80, 2.32, .90), (s * .715, 2.00, 1.115), (s * .622, 1.70, 1.302), (s * .585, 1.52, 1.392)], [.042, .038, .036, .04], "headliner", 12, .62); tube("bpillar", [(s * .83, .80, .60), (s * .80, .80, .96), (s * .69, .80, 1.22), (s * .605, .80, 1.40)], [.085, .075, .062, .07], "headliner", 12, .42, (0, 1, 0))
        tube("cpillar", [(s * .80, -.34, .93), (s * .69, -.08, 1.19), (s * .58, .16, 1.375)], [.13, .11, .10], "headliner", 12, .42, (1, 0, 0)); tube("rail", [(s * .585, 1.54, 1.392), (s * .605, 1.1, 1.412), (s * .605, .5, 1.41), (s * .575, .12, 1.375)], .034, "headliner", 10)
        # Door: sill, soft panel, armrest, handle and a speaker.
        for y0, y1 in ((.84, 2.16), (-.30, .76)):
            pr = [(.885, .30), (.86, .32), (.845, .48), (.838, .62), (.792, .655), (.79, .705), (.842, .735), (.846, .87), (.835, .935), (.862, .956), (.895, .95)]; grid("door", [[(s * x, y, z) for x, z in pr] for y in (y0, y0 + .02, y0 + .3, y1 - .3, y1 - .02, y1)], lambda i, j: "cloth" if j in (6,) else "dash" if j >= 7 else "trim", 1, [("ring", 9, .6)], mirror=False)
            pillow("pull", (s * .815, (y0 + y1) / 2 + .16, .80), (.02, .12, .03), "satin"); tube("belt", [(s * .868, y0, .958), (s * .868, y1, .952)], .007, "dark", 6)
        cyl("speaker", (s * .842, 1.88, .44), .075, .01, "dark", "X", 28)
        x = s * .37
        if s > 0:
            pillow("seat", (x, 1.22, .50), (.50, .52, .16), "cloth"); pillow("seatback", (x, .93, .84), (.46, .15, .64), "cloth", ("X", 14)); pillow("rest", (x, .845, 1.235), (.26, .10, .17), "cloth", ("X", 10))
            for t in (1, -1): pillow("bolster", (x + t * .205, .965, .80), (.09, .17, .50), "trim", ("X", 14)); cyl("post", (x + t * .05, .865, 1.13), .007, .12, "chrome", "Z", 8)
        else: pillow("seatback", (x, .70, .80), (.46, .13, .60), "cloth", ("X", 12))
        pillow("rearrest", (s * .36, -.06, 1.03), (.24, .09, .14), "cloth"); pillow("rearback", (s * .35, .0, .78), (.60, .15, .46), "cloth", ("X", 14)); pillow("rearseat", (s * .35, .28, .48), (.62, .5, .16), "cloth")
        tube("belt", [(s * .655, .78, 1.22), (s * .62, .76, .9), (s * .60, .8, .6)], .02, "dark", 6, .1, (1, 0, 0)); pillow("visor", (s * .33, 1.43, 1.392), (.40, .15, .016), "headliner", ("X", 9)); tube("grab", [(s * .575, 1.30, 1.37), (s * .548, 1.26, 1.345), (s * .548, 1.10, 1.345), (s * .575, 1.06, 1.37)], .009, "headliner", 8)
    box("shelf", (0, -.24, .955), (1.45, .44, .02), "dash", .008); box("carpet", (0, 1.2, .33), (1.6, 2.6, .03), "dark")
    g = [(.10, .575, 1.37), (.45, .60, 1.418), (1.15, .60, 1.425), (1.55, .575, 1.395)]; grid("roofliner", [[(w, y, z), (w * .8, y, z + .018), (w * .4, y, z + .03), (0, y, z + .032)] for y, w, z in g], lambda i, j: "headliner", 1, face=(0, 0, -1)); tube("header", [(-.59, 1.545, 1.395), (-.3, 1.575, 1.418), (.3, 1.575, 1.418), (.59, 1.545, 1.395)], .028, "headliner", 10)
    pillow("dome", (0, 1.38, 1.412), (.16, .20, .028), "headliner"); tube("mirrorstem", [(-.02, 1.585, 1.405), (-.02, 1.645, 1.375), (-.02, 1.645, 1.325)], .010, "dark", 8)
    for s in (1, -1): pillow("mirrorcase", (s * .985, 2.0, .935), (.262, .125, .20), "paint", soft=.22); box("stalk", (s * .875, 2.03, .925), (.1, .05, .03), "dark", .008)

def wheel():
    """Steering wheel, centred on the origin, facing the driver (-Y)."""
    ring = [(math.cos(a) * .182, 0, math.sin(a) * .182) for a in (2 * math.pi * k / 48 for k in range(49))]; tube("rim", ring, .0155, "dash", 12, 1.15, (0, 1, 0))
    for s in (1, -1):
        for a in (-.30, .30): tube("grip", [(s * math.cos(a + d) * .182, 0, math.sin(a + d) * .182) for d in (-.10, 0, .10)], [.0165, .0185, .0165], "trim", 12, 1.1, (0, 1, 0))
        tube("spoke", [(s * .055, .018, .004), (s * .115, .012, .008), (s * .172, 0, .012)], [.026, .020, .022], "trim", 10, .45, (0, 1, 0)); tube("spokeline", [(s * .068, .004, -.020), (s * .12, .002, -.014), (s * .165, -.004, -.010)], .0035, "satin", 6)
        pillow("buttons", (s * .108, .000, .009), (.052, .012, .030), "dark"); [box("key", (s * (.095 + k * .025), -.007, .009), (.018, .004, .018), "satin", .002) for k in range(2)]
    tube("spokeb", [(0, .018, -.05), (0, .010, -.115), (0, 0, -.172)], [.030, .022, .024], "trim", 10, .4, (1, 0, 0)); pillow("hub", (0, .010, -.008), (.145, .05, .118), "dash", soft=.38); cyl("column", (0, .09, -.01), .045, .14, "trim", "Y", 20)
    tube("levers", [(-.05, .05, .02), (-.19, .045, .055)], [.009, .011], "dark", 8); tube("levers", [(.05, .05, .02), (.19, .045, .055)], [.009, .011], "dark", 8)

def gable(w, d, h, rise, along_x=True, e=.45, at=(0, 0)):
    """Two roof slopes with an overhang, and the wall triangles under them."""
    X, Y = at; t = .12; bm = bmesh.new(); L = (w if along_x else d) / 2 + e; S = (d if along_x else w) / 2; k = rise / S; z1 = h - e * k
    def P(a, b, z): return (X + a, Y + b, z) if along_x else (X + b, Y + a, z)
    for s in (1, -1):
        v = [bm.verts.new(P(*p)) for p in ((-L, 0, h + rise), (L, 0, h + rise), (L, s * (S + e), z1), (-L, s * (S + e), z1), (-L, 0, h + rise - t), (L, 0, h + rise - t), (L, s * (S + e), z1 - t), (-L, s * (S + e), z1 - t))]
        for f in ((0, 1, 2, 3), (4, 5, 6, 7), (2, 3, 7, 6), (1, 2, 6, 5), (0, 3, 7, 4)): bm.faces.new([v[i] for i in f])
    obj("roof", bm, "shingles", 0)
    for s in (1, -1):
        a, b, ht = P(0, s * (S + e), 0), P(1, 0, 0), z1 - .06; c = (P(0, s * (S + e + .04), ht)); box("gutter", c, (2 * L, .1, .1) if along_x else (.1, 2 * L, .1), "white", .015)
        for q in (1, -1):
            p0 = Vector(P(q * (L + .01), 0, h + rise - .09)); p1 = Vector(P(q * (L + .01), s * (S + e), z1 - .09)); tube("fascia", [p0, p1], .085, "white", 4, .35, (1, 0, 0) if along_x else (0, 1, 0))
def gable_wall(w, d, h, rise, m, along_x=True, at=(0, 0)):
    X, Y = at; bm = bmesh.new()
    for q in (1, -1):
        a, b = [[bm.verts.new(p) for p in (((X + q * (w / 2 - t), Y - d / 2, h), (X + q * (w / 2 - t), Y + d / 2, h), (X + q * (w / 2 - t), Y, h + rise - .05)) if along_x else ((X - w / 2, Y + q * (d / 2 - t), h), (X + w / 2, Y + q * (d / 2 - t), h), (X, Y + q * (d / 2 - t), h + rise - .05)))] for t in (0, .1)]
        bm.faces.new(a); bm.faces.new(b); [bm.faces.new((a[i], a[(i + 1) % 3], b[(i + 1) % 3], b[i])) for i in range(3)]
    obj("gwall", bm, m, 0)
def window(x, y, z, w, h, panes=2, side=None):
    """Framed window on a wall facing -Y (or a side wall when side is +1 or -1)."""
    def b(n, dx, dz, sx, sz, dep, out, m, bev=.008):
        if side: box(n, (x + side * out, y + dx, z + dz), (dep, sx, sz), m, bev)
        else: box(n, (x + dx, y - out, z + dz), (sx, dep, sz), m, bev)
    b("win", 0, 0, w, h, .04, .01, "window", 0)
    for s in (1, -1): b("frame", s * (w / 2 + .03), 0, .09, h + .15, .10, .03, "white"); b("frame", 0, s * (h / 2 + .03), w + .15, .09, .10, .03, "white")
    for k in range(1, panes): b("frame", -w / 2 + w * k / panes, 0, .05, h, .07, .025, "white")
    b("sill", 0, -h / 2 - .1, w + .3, .08, .20, .06, "stone")
def front_door(x, y, z=.45):
    box("door", (x, y - .02, z + 1.04), (.94, .07, 2.06), "door", .01); [box("panel", (x + s * .22, y - .065, z + q), (.30, .03, .62), "door", .012) for s in (1, -1) for q in (.5, 1.28)]
    for s in (1, -1): box("frame", (x + s * .53, y - .03, z + 1.06), (.11, .12, 2.14), "white", .01)
    box("frame", (x, y - .03, z + 2.14), (1.18, .12, .12), "white", .01); cyl("knob", (x + .36, y - .09, z + 1.0), .035, .05, "chrome", "Y", 12); box("light", (x + .85, y - .09, z + 1.8), (.12, .14, .24), "lamp", .02)
    for k in range(3): box("step", (x, y - .75 - k * .28, z - .075 - k * .15), (1.9, 1.5 - k * 0.0, .15), "stone", .01)
def garage(x, y, w=2.7):
    box("gar", (x, y - .01, 1.12), (w, .06, 2.2), "garage", .01)
    for r in range(4):
        for c in range(4): box("gp", (x - w / 2 + w * (c + .5) / 4, y - .045, .32 + r * .54), (w / 4 - .14, .03, .38), "window" if r == 3 else "garage", .012)
    for s in (1, -1): box("frame", (x + s * (w / 2 + .07), y - .03, 1.15), (.14, .12, 2.34), "white", .01)
    box("frame", (x, y - .03, 2.3), (w + .28, .12, .14), "white", .01)

def house(k):
    global LO; LO = "house"                                    # houses are seen from across the street, so edges stay simple
    if k == 1:                                                   # two storeys, brick below and siding above, attached garage
        w, d = 8.6, 9; box("wall", (0, 0, 1.5), (w, d, 3.0), "brick"); box("wall2", (0, 0, 4.2), (w + .04, d + .04, 2.5), "siding"); box("band", (0, 0, 3.0), (w + .14, d + .14, .18), "white", .01); gable(w, d, 5.42, 2.5); gable_wall(w, d, 5.42, 2.5, "siding"); y = -d / 2
        front_door(-.3, y); window(-2.7, y, 1.75, 2.1, 1.45, 3); window(-2.7, y, 4.25, 1.7, 1.35); window(-.2, y, 4.25, 1.0, 1.2, 1); box("gwallb", (5.9, .8, 1.35), (3.4, 6.5, 2.7), "brick"); gable(3.4, 6.5, 2.7, 1.3, False, .35, (5.9, .8)); gable_wall(3.4, 6.5, 2.7, 1.3, "siding", False, (5.9, .8)); garage(5.9, .8 - 3.25); window(2.6, y, 4.25, 1.7, 1.35); window(2.5, y, 1.75, 1.6, 1.4)
        for s in (1, -1): window(s * w / 2, 1.5, 4.25, 1.3, 1.3, 2, s)
        box("chim", (-3.1, 2.2, 6.3), (.8, .8, 3.6), "brick", .01); box("cap", (-3.1, 2.2, 8.12), (.95, .95, .12), "stone", .01)
        box("porch", (-.3, y - .9, 2.95), (2.6, 2.0, .16), "white", .02); [cyl("col", (-.3 + s * 1.1, y - 1.7, 1.55), .09, 2.7, "white", "Z", 14) for s in (1, -1)]
    elif k == 2:                                                 # bungalow with a wide front window
        w, d = 12, 8.4; box("wall", (0, 0, 1.6), (w, d, 3.2), "brick"); gable(w, d, 3.2, 2.0); gable_wall(w, d, 3.2, 2.0, "siding"); y = -d / 2; window(-3.4, y, 1.9, 2.9, 1.5, 3); front_door(-.5, y); window(1.7, y, 2.05, 1.5, 1.15); window(4.3, y, 2.05, 1.5, 1.15)
        for s in (1, -1): window(s * w / 2, -1, 2.0, 1.4, 1.1, 2, s)
        box("chim", (2.2, 1.5, 4.8), (.8, .8, 2.2), "brick", .01); box("cap", (2.2, 1.5, 5.95), (.95, .95, .12), "stone", .01); box("found", (0, 0, .2), (w + .06, d + .06, .4), "stone", .01)
    else:                                                        # two-storey with a front gable
        w, d = 9.4, 8.6; box("wall", (0, 0, 2.75), (w, d, 5.5), "brick"); gable(w, d, 5.5, 2.3); gable_wall(w, d, 5.5, 2.3, "siding"); box("bay", (-2.5, -d / 2 - .55, 2.75), (3.6, 1.1, 5.5), "brick"); gable(3.6, 5.5, 5.5, 1.5, False, .35, (-2.5, -2.1)); gable_wall(3.6, 5.5, 5.5, 1.5, "siding", False, (-2.5, -2.1)); y = -d / 2
        window(-2.5, y - 1.1, 1.8, 2.3, 1.5, 3); window(-2.5, y - 1.1, 4.3, 1.9, 1.35); front_door(.6, y); window(3.1, y, 4.3, 1.7, 1.35); garage(3.1, y, 2.5); window(.7, y, 4.3, 1.0, 1.2, 1); box("canopy", (.6, y - .55, 2.85), (1.9, 1.2, .14), "white", .02)
        for s in (1, -1): window(s * w / 2, 1, 4.3, 1.3, 1.3, 2, s)

def leaves(cards, centre, squash=(1, 1, 1)):
    """Foliage cards. Normals point out from the middle of the crown, so the tree is lit like one soft volume."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); ns = []
    for c, r, q in cards:
        vs = [bm.verts.new(Vector(c) + q @ Vector((x * r, 0, z * r))) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f = bm.faces.new(vs)
        for l, t in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = t
    me = bpy.data.meshes.new("leaf"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("leaf", me); bpy.context.collection.objects.link(o); me.materials.append(mat("leaf"))
    for p in me.polygons: p.use_smooth = True
    if hasattr(me, "use_auto_smooth"): me.use_auto_smooth = True
    me.normals_split_custom_set([tuple(((me.vertices[l.vertex_index].co - Vector(centre)).normalized() + Vector((0, 0, .35))).normalized()) for l in me.loops])
def turn(rng, tilt=.9): return Matrix.Rotation(rng.uniform(0, 6.28), 3, "Z") @ Matrix.Rotation(rng.uniform(-tilt, tilt), 3, "X") @ Matrix.Rotation(rng.uniform(-.5, .5), 3, "Y")
def tree(k):
    rng = random.Random(k * 11)
    if k == 3:                                                   # spruce
        tube("trunk", [(0, 0, 0), (0, 0, 7.6)], [.17, .02], "bark", 8); cards = []
        for i in range(14):
            z = .9 + i * .5; R = 2.0 * (1 - i / 15) + .15
            for a in range(max(5, 9 - i // 3)): t = a * 6.28 / max(5, 9 - i // 3) + i * .7; c = Vector((math.cos(t) * R * .5, math.sin(t) * R * .5, z - R * .10)); cards.append((c, R * .62, Matrix.Rotation(t, 3, "Z") @ Matrix.Rotation(math.radians(24), 3, "Y") @ Matrix.Rotation(math.radians(rng.uniform(50, 88)), 3, "X")))
        leaves(cards, (0, 0, 1.6)); return
    H, R, n = ((3.1, 2.35, 92), (2.6, 1.75, 64))[k - 1]; top = H + R * 1.15; tube("trunk", [(0, 0, 0), (.04, .02, H * .5), (-.03, .05, H), (.05, 0, top)], [.21, .16, .13, .04], "bark", 9); cards = []
    for i in range(6): a = i * 1.05 + rng.random(); z = H * .72 + i * .22; tube("branch", [(0, 0, z), (math.cos(a) * R * .35, math.sin(a) * R * .35, z + R * .35), (math.cos(a) * R * .72, math.sin(a) * R * .72, z + R * .62)], [.07, .05, .02], "bark", 6)
    for i in range(n):
        u = 1 - 2 * (i + .5) / n; a = i * 2.39996; r = R * rng.uniform(.58, .92); h = math.sqrt(1 - u * u); c = (math.cos(a) * h * r, math.sin(a) * h * r, top + u * r * (.92 if u > 0 else .62)); cards.append((c, rng.uniform(.62, .95) * (R / 2.1), turn(rng)))
    leaves(cards, (0, 0, top - R * .3))
def shrub():
    rng = random.Random(4); cards = []
    for i in range(26): a = i * 2.4; u = rng.random(); r = .55; cards.append(((math.cos(a) * r * math.sqrt(1 - u * u), math.sin(a) * r * math.sqrt(1 - u * u), .32 + u * .42), rng.uniform(.30, .42), turn(rng)))
    leaves(cards, (0, 0, .1))

def metre_uv(me):
    uv = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        n = p.normal; ax = max(range(3), key=lambda i: abs(n[i]) * (1.0 if i < 2 else 1.25))
        for li in p.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if ax == 2: uv.data[li].uv = (v.x, v.y / max(.3, n.z)) if abs(n.y) >= abs(n.x) else (v.y, v.x / max(.3, n.z))
            else: uv.data[li].uv = (v.y if ax == 0 else v.x, v.z)

ASSETS = dict(sedan=lambda: car("sedan"), suv=lambda: car("suv"), hatch=lambda: car("hatch"), sedan_lo=lambda: car("sedan"), suv_lo=lambda: car("suv"), hatch_lo=lambda: car("hatch"), cabin=cabin, wheel=wheel, house1=lambda: house(1), house2=lambda: house(2), house3=lambda: house(3), tree1=lambda: tree(1), tree2=lambda: tree(2), tree3=lambda: tree(3), shrub=shrub)
only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for name, fn in ASSETS.items():
    if only and name not in only: continue
    reset(); LO = name.endswith("_lo"); fn()
    for o in list(bpy.data.objects):
        if o.type == "MESH": apply(o)
    # Split by material, then join, so each model has one mesh per material.
    for o in [o for o in bpy.data.objects if len(o.data.materials) > 1]:
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.separate(type="MATERIAL"); bpy.ops.object.mode_set(mode="OBJECT")
    groups = {}
    for o in list(bpy.data.objects):
        if not o.data.polygons: bpy.data.objects.remove(o); continue
        groups.setdefault(o.data.materials[o.data.polygons[0].material_index].name, []).append(o)
    for m, group in groups.items():
        bpy.ops.object.select_all(action="DESELECT")
        for o in group: o.select_set(True)
        bpy.context.view_layer.objects.active = group[0]
        if len(group) > 1: bpy.ops.object.join()
        bpy.context.object.name = m; me = bpy.context.object.data
        if not me.use_auto_smooth: me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(40)
        if m != "leaf": metre_uv(bpy.context.object.data)
    if PREVIEW:
        s = bpy.context.scene; s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.color_type = "MATERIAL"; s.display.shading.light = "STUDIO"; s.display.shading.show_cavity = True; s.display.shading.show_specular_highlight = True; s.render.resolution_x, s.render.resolution_y = 800, 450
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); s.collection.objects.link(cam); s.camera = cam; cam.data.clip_start = .02
        if name == "cabin": cam.location = (-.37, 1.10, 1.19); cam.data.angle = math.radians(98); cam.rotation_euler = (math.radians(87), 0, 0)
        else:
            isc = name in ("sedan", "suv", "hatch"); k = .95 if isc else dict(wheel=.11, shrub=.35).get(name, 2.7); c = Vector((0, 1.3 if isc else 0, .65 * k if k > .2 else 0)); cam.location = c + Vector((3.6 * k, 4.6 * k if isc else -4.6 * k, 1.5 * k)); cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = os.path.join(PREVIEW, name + ".png"); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(cam)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, use_mesh_modifiers=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", add_leaf_bones=False)
    print("built", name, sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH"), "triangles", sorted(groups))
