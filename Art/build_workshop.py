# robtail — сборка мастерской в Blender.
# Запуск: blender -b --python build_workshop.py -- <папка рендеров> <режим>; режим fbx выгружает модели в Art/export/fbx.
# Все размеры совпадают с объектами в Unity. Координаты пишутся как в Unity (x вправо, y вверх, z от камеры)
# и переводятся в Blender (x, z, y). 1 единица ≈ 25 см: робот ~48 см, верстак 1,25 × 0,75 м.
import bpy, bmesh, math, sys, os

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARGS[0] if ARGS else os.path.join(os.path.dirname(bpy.data.filepath or __file__), "renders")
os.makedirs(OUT, exist_ok=True)
FONT_PATH = r"C:\Windows\Fonts\arialbd.ttf"

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
COL = scene.collection
pi = math.pi


def ub(x, y, z): return (x, z, y)
def us(x, y, z): return (x, z, y)
def srgb(r, g, b): return tuple(c ** 2.2 for c in (r, g, b))


# ---------- материалы ----------
MATS = {}
def M(name, col, rough=0.6, metal=0.0, emit=None, es=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*srgb(*col), 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if emit:
        p.inputs["Emission Color"].default_value = (*srgb(*emit), 1)
        p.inputs["Emission Strength"].default_value = es
    m.diffuse_color = (*srgb(*col), 1)
    MATS[name] = m
    return m

YEL = M("Robot_Yellow", (0.96, 0.66, 0.16), 0.45)
YEL2 = M("Robot_Yellow_Light", (1.0, 0.78, 0.33), 0.5)
DARK = M("Robot_Dark", (0.16, 0.17, 0.19), 0.55)
RUBBER = M("Rubber", (0.09, 0.09, 0.1), 0.85)
METAL = M("Metal", (0.62, 0.64, 0.67), 0.35, 0.8)
STEEL_D = M("Steel_Dark", (0.32, 0.34, 0.37), 0.4, 0.7)
SCREEN = M("Screen", (0.03, 0.07, 0.08), 0.25)
EYE = M("Eye_Glow", (0.35, 0.95, 1.0), 0.3, emit=(0.35, 0.95, 1.0), es=6)
AMBER = M("Amber_Glow", (1.0, 0.6, 0.15), 0.3, emit=(1.0, 0.55, 0.12), es=4)
REDGLOW = M("Red_Glow", (1.0, 0.15, 0.1), 0.3, emit=(1.0, 0.12, 0.08), es=5)
RED = M("Red", (0.86, 0.16, 0.12), 0.4)
STRIPE = M("Stripe_Black", (0.08, 0.08, 0.08), 0.6)
BAT = M("Battery_Blue", (0.2, 0.42, 0.62), 0.45)
BAT_STRIPE = M("Battery_Stripe", (0.98, 0.86, 0.25), 0.5)
ALU = M("Aluminium", (0.78, 0.8, 0.82), 0.3, 0.85)
TEAL = M("Teal", (0.1, 0.55, 0.58), 0.45)
DRIVE = M("Drive_Navy", (0.2, 0.26, 0.36), 0.45, 0.3)
COPPER = M("Copper", (0.85, 0.48, 0.25), 0.35, 0.9)
BRASS = M("Brass", (0.85, 0.68, 0.3), 0.35, 0.9)
ORANGE = M("Tester_Orange", (1.0, 0.48, 0.12), 0.55)
LCD = M("LCD", (0.45, 0.62, 0.42), 0.3, emit=(0.5, 0.75, 0.45), es=0.6)
WOOD = M("Wood", (0.62, 0.41, 0.24), 0.7)
WOOD2 = M("Wood_Alt", (0.55, 0.35, 0.2), 0.7)
WOOD_D = M("Wood_Dark", (0.36, 0.22, 0.13), 0.75)
CRATE = M("Crate_Wood", (0.78, 0.6, 0.38), 0.75)
WALL = M("Wall_Plaster", (0.78, 0.68, 0.55), 0.9)
WALL_LOW = M("Wall_Panel", (0.42, 0.5, 0.45), 0.8)
PEG = M("Pegboard", (0.72, 0.56, 0.38), 0.85)
FLOOR = M("Floor_Wood", (0.42, 0.29, 0.19), 0.8)
PAPER = M("Paper", (0.95, 0.91, 0.8), 0.9)
BLUEPRINT = M("Blueprint", (0.18, 0.36, 0.62), 0.9)
BP_LINE = M("Blueprint_Line", (0.85, 0.92, 1.0), 0.9)
SKY = M("Window_Sky", (1.0, 0.62, 0.4), 0.5, emit=(1.0, 0.55, 0.35), es=2.2)
BULB = M("Bulb_Warm", (1.0, 0.8, 0.5), 0.3, emit=(1.0, 0.72, 0.4), es=8)
TOOLRED = M("Tool_Red", (0.78, 0.14, 0.12), 0.45, 0.2)
MUG = M("Mug", (0.22, 0.6, 0.62), 0.35)
COFFEE = M("Coffee", (0.2, 0.11, 0.06), 0.2)
CARDBOARD = M("Cardboard", (0.72, 0.55, 0.36), 0.85)
PLANT = M("Plant", (0.3, 0.6, 0.3), 0.7)
POT = M("Pot", (0.75, 0.4, 0.28), 0.8)


# ---------- примитивы ----------
def _obj(name, me, mat, parent):
    o = bpy.data.objects.new(name, me)
    COL.objects.link(o)
    if mat:
        me.materials.append(mat)
    if parent:
        o.parent = parent
    return o


def _bevel(o, w, seg):
    if w > 0.002:
        md = o.modifiers.new("Bevel", "BEVEL")
        md.width = w
        md.segments = seg
        md.limit_method = "ANGLE"


def box(name, c, s, mat, bev=0.02, seg=1, parent=None, rot=None):
    """c и s — в координатах Unity относительно родителя."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sb = us(*s)
    for v in bm.verts:
        v.co.x *= sb[0]; v.co.y *= sb[1]; v.co.z *= sb[2]
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = _obj(name, me, mat, parent)
    o.location = ub(*c)
    if rot:
        o.rotation_euler = rot
    _bevel(o, min(bev, 0.45 * min(s)), seg)
    return o


def cyl(name, c, r, d, axis, mat, seg=12, bev=0.0, parent=None, r2=None, rot=None):
    """axis — ось Unity: 'x', 'y' (вверх) или 'z' (вперёд)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                          radius1=r, radius2=r if r2 is None else r2, depth=d)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = _obj(name, me, mat, parent)
    o.location = ub(*c)
    o.rotation_euler = rot or {"x": (0, pi / 2, 0), "y": (0, 0, 0), "z": (pi / 2, 0, 0)}[axis]
    _bevel(o, bev, 1)
    return o


def tube(name, c, r_out, r_in, h, floor, mat, seg=16, parent=None):
    """Полый цилиндр (стакан): стенки, кромка, дно внутри и снаружи. c — центр низа, ось вверх."""
    bm = bmesh.new()
    def ring(r, y):
        return [bm.verts.new(ub(r * math.cos(2 * pi * i / seg), y, r * math.sin(2 * pi * i / seg))) for i in range(seg)]
    ob, ot, it, ib = ring(r_out, 0.0), ring(r_out, h), ring(r_in, h), ring(r_in, floor)
    for a, b in ((ob, ot), (ot, it), (it, ib)):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    bm.faces.new(ib)
    bm.faces.new(ob)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = _obj(name, me, mat, parent)
    o.location = ub(*c)
    return o


def torus(name, c, R, r, mat, seg=16, ring=8, parent=None):
    """Кольцо в вертикальной плоскости XY (координаты Unity) — ручка кружки."""
    bm = bmesh.new()
    rows = []
    for i in range(seg):
        a = 2 * pi * i / seg
        rows.append([bm.verts.new(ub((R + r * math.cos(2 * pi * j / ring)) * math.cos(a),
                                     (R + r * math.cos(2 * pi * j / ring)) * math.sin(a),
                                     r * math.sin(2 * pi * j / ring))) for j in range(ring)])
    for i in range(seg):
        for j in range(ring):
            bm.faces.new((rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % ring], rows[i][(j + 1) % ring]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = _obj(name, me, mat, parent)
    o.location = ub(*c)
    return o


def ball(name, c, r, mat, sub=1, parent=None, scale=None):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = _obj(name, me, mat, parent)
    o.location = ub(*c)
    if scale:
        o.scale = us(*scale)
    return o


_font = None
def text(name, body, c, size, mat, parent=None, rot=(pi / 2, 0, 0), extrude=0.008, align="CENTER"):
    global _font
    if _font is None:
        _font = bpy.data.fonts.load(FONT_PATH) if os.path.exists(FONT_PATH) else None
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = body
    if _font:
        cu.font = _font
    cu.size = size
    cu.extrude = extrude
    cu.align_x = align
    cu.align_y = "CENTER"
    o = bpy.data.objects.new(name, cu)
    COL.objects.link(o)
    cu.materials.append(mat)
    if parent:
        o.parent = parent
    o.location = ub(*c)
    o.rotation_euler = rot
    return o


def group(name, c=(0, 0, 0), parent=None, rot=None):
    e = bpy.data.objects.new(name, None)
    COL.objects.link(e)
    e.empty_display_size = 0.2
    if parent:
        e.parent = parent
    e.location = ub(*c)
    if rot:
        e.rotation_euler = rot
    return e


# ---------- робот ----------
def build_robot(root):
    body = group("Body_Visual", parent=root)
    # гусеницы
    for side in (-1, 1):
        x = 0.52 * side
        box(f"Track_{side}", (x, 0.16, 0.2), (0.2, 0.3, 0.7), RUBBER, 0.13, 3, body)
        for i, z in enumerate((-0.03, 0.2, 0.43)):
            cyl(f"Wheel_{side}_{i}", (x + 0.105 * side, 0.15, z), 0.1, 0.04, "x", STEEL_D, 10, 0.01, body)
            cyl(f"Hub_{side}_{i}", (x + 0.13 * side, 0.15, z), 0.04, 0.02, "x", YEL, 8, 0, body)
        box(f"Fender_{side}", (x, 0.335, 0.2), (0.24, 0.04, 0.78), YEL, 0.015, 1, body)
    box("Chassis", (0, 0.33, 0.2), (0.86, 0.1, 0.72), DARK, 0.03, 1, body)
    # корпус
    box("Torso", (0, 0.84, 0.1), (1.1, 1.02, 0.6), YEL, 0.07, 2, body)
    box("Torso_Band", (0, 0.4, 0.1), (1.12, 0.06, 0.62), DARK, 0.02, 1, body)
    for side in (-1, 1):  # предупреждающая полоса на боку
        for i in range(4):
            box(f"Hazard_{side}_{i}", (0.553 * side, 1.18, -0.08 + i * 0.12), (0.01, 0.07, 0.05), STRIPE, 0, 1, body,
                rot=(0.6, 0, 0))
    text("Number", "RT-08", (-0.556, 0.85, 0.1), 0.13, DARK, body, rot=(pi / 2, 0, -pi / 2))
    # передний отсек батареи
    box("Bay_Front_Back", (0, 0.7, -0.205), (0.86, 0.86, 0.02), DARK, 0.005, 1, body)
    box("Bay_Front_Top", (0, 1.15, -0.28), (0.98, 0.06, 0.16), STEEL_D, 0.01, 1, body)
    box("Bay_Front_Bottom", (0, 0.25, -0.28), (0.98, 0.06, 0.16), STEEL_D, 0.01, 1, body)
    for side in (-1, 1):
        box(f"Bay_Front_Side_{side}", (0.46 * side, 0.7, -0.28), (0.06, 0.96, 0.16), STEEL_D, 0.01, 1, body)
    box("Battery_Connector", (0, 0.98, -0.22), (0.24, 0.05, 0.04), COPPER, 0.005, 1, body)
    # задний отсек
    box("Bay_Rear_Back", (0, 0.72, 0.405), (0.86, 0.86, 0.02), DARK, 0.005, 1, body)
    box("Bay_Rear_Top", (0, 1.17, 0.49), (0.98, 0.06, 0.16), STEEL_D, 0.01, 1, body)
    box("Bay_Rear_Bottom", (0, 0.27, 0.49), (0.98, 0.06, 0.16), STEEL_D, 0.01, 1, body)
    for side in (-1, 1):
        box(f"Bay_Rear_Side_{side}", (0.46 * side, 0.72, 0.49), (0.06, 0.96, 0.16), STEEL_D, 0.01, 1, body)
    # голова
    cyl("Neck", (0, 1.4, 0.05), 0.12, 0.14, "y", STEEL_D, 10, 0.01, body)
    box("Head", (0, 1.6, 0.05), (0.8, 0.38, 0.5), YEL, 0.08, 2, body)
    box("Visor", (0, 1.775, -0.17), (0.84, 0.04, 0.14), DARK, 0.015, 1, body)
    box("Face", (0, 1.59, -0.2), (0.62, 0.26, 0.02), SCREEN, 0.01, 1, body)
    for side in (-1, 1):
        box(f"Eye_{side}", (0.14 * side, 1.61, -0.212), (0.13, 0.1, 0.01), EYE, 0.02, 2, body)
        cyl(f"Ear_{side}", (0.42 * side, 1.6, 0.05), 0.085, 0.06, "x", DARK, 10, 0.01, body)
        cyl(f"Ear_Lens_{side}", (0.455 * side, 1.6, 0.05), 0.05, 0.02, "x", AMBER, 10, 0, body)
    box("Mouth", (0, 1.52, -0.212), (0.12, 0.02, 0.01), EYE, 0, 1, body)
    cyl("Antenna", (0.24, 1.92, 0.18), 0.012, 0.28, "y", METAL, 6, 0, body)
    ball("Antenna_Tip", (0.24, 2.07, 0.18), 0.035, REDGLOW, 1, body)
    # подъёмная мачта справа (по ней ездит рука)
    box("Lift_Rail", (0.6, 0.98, -0.02), (0.05, 1.36, 0.07), METAL, 0.01, 1, body)
    box("Lift_Rail_Cap", (0.6, 1.68, -0.02), (0.09, 0.04, 0.11), DARK, 0.01, 1, body)
    # левая рука-помощник (декор)
    ball("LArm_Shoulder", (-0.63, 1.12, 0.05), 0.09, STEEL_D, 1, body)
    box("LArm_Upper", (-0.68, 0.94, 0.02), (0.09, 0.32, 0.09), YEL, 0.02, 1, body)
    ball("LArm_Elbow", (-0.68, 0.76, 0.0), 0.06, STEEL_D, 1, body)
    box("LArm_Fore", (-0.68, 0.76, -0.12), (0.08, 0.08, 0.22), YEL, 0.02, 1, body)
    cyl("LArm_Wrist", (-0.68, 0.76, -0.24), 0.045, 0.04, "z", DARK, 8, 0, body)
    box("LArm_Finger_A", (-0.71, 0.79, -0.29), (0.025, 0.025, 0.08), METAL, 0.005, 1, body)
    box("LArm_Finger_B", (-0.65, 0.73, -0.29), (0.025, 0.025, 0.08), METAL, 0.005, 1, body)
    # спина и плечи
    cyl("Exhaust", (-0.38, 1.45, 0.3), 0.04, 0.3, "y", METAL, 8, 0, body)
    cyl("Exhaust_Cap", (-0.38, 1.61, 0.3), 0.055, 0.03, "y", DARK, 8, 0, body)
    ball("Status_Lamp", (-0.42, 1.36, -0.1), 0.05, AMBER, 1, body)
    for side in (-1, 1):
        for y in (0.42, 1.28):
            cyl(f"Bolt_{side}_{y}", (0.5 * side, y, -0.205), 0.02, 0.02, "z", METAL, 6, 0, body)
    return body


def build_arm(arm):
    """Рука-погрузчик: каретка на мачте, стрела, предплечье и захват. Координаты — от центра Arm."""
    o = (0.75, 0.9, -0.1)
    def L(x, y, z): return (x - o[0], y - o[1], z - o[2])
    box("Carriage", L(0.655, 0.9, -0.02), (0.13, 0.24, 0.16), DARK, 0.02, 1, arm)
    box("Boom", L(0.75, 0.93, -0.2), (0.14, 0.12, 0.42), YEL, 0.03, 1, arm)
    cyl("Elbow", L(0.75, 0.93, -0.38), 0.08, 0.18, "x", STEEL_D, 10, 0.01, arm)
    box("Forearm", L(0.75, 0.7, -0.38), (0.1, 0.42, 0.1), YEL, 0.025, 1, arm)
    cyl("Piston", L(0.75, 0.78, -0.22), 0.02, 0.3, "y", METAL, 6, 0, arm, rot=(pi / 2 + 0.75, 0, 0))
    box("Gripper_Bar", L(0.75, 0.47, -0.35), (0.54, 0.06, 0.15), DARK, 0.015, 1, arm)
    for x in (0.515, 0.985):
        box(f"Finger_{x}", L(x, 0.36, -0.35), (0.04, 0.2, 0.13), METAL, 0.01, 1, arm)
        box(f"Finger_Pad_{x}", L(x + (0.025 if x < 0.75 else -0.025), 0.3, -0.35), (0.012, 0.08, 0.1), RUBBER, 0, 1, arm)


def build_front_cover(c):
    box("Plate", (0, 0, 0), (0.9, 0.9, 0.08), YEL2, 0.04, 2, c)
    for i in range(5):
        box(f"Grille_{i}", (0, 0.2 - i * 0.07, -0.042), (0.5, 0.025, 0.01), DARK, 0, 1, c)
    box("Handle", (0, -0.33, -0.06), (0.26, 0.05, 0.04), DARK, 0.015, 1, c)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(f"Bolt_{sx}_{sy}", (0.38 * sx, 0.38 * sy, -0.042), 0.022, 0.015, "z", METAL, 6, 0, c)
    box("Warning", (0, 0.33, -0.042), (0.22, 0.08, 0.005), STRIPE, 0, 1, c)
    text("Warning_Text", "220V", (0, 0.33, -0.046), 0.06, YEL2, c, rot=(pi / 2, 0, 0), extrude=0.002)


def build_rear_cover(c):
    box("Plate", (0, 0, 0), (0.9, 0.9, 0.08), YEL2, 0.04, 2, c)
    for i in range(6):
        box(f"Vent_{i}", (0, 0.25 - i * 0.08, 0.042), (0.6, 0.03, 0.01), DARK, 0, 1, c)
    box("Handle", (0, -0.34, 0.06), (0.26, 0.05, 0.04), DARK, 0.015, 1, c)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(f"Bolt_{sx}_{sy}", (0.38 * sx, 0.38 * sy, 0.042), 0.022, 0.015, "z", METAL, 6, 0, c)


def build_sockets(root):
    s = group("Sockets_Visual", parent=root)
    box("CoolingSocket", (0, 0.72, 0.43), (0.36, 0.31, 0.04), STEEL_D, 0.01, 1, s)
    box("DriveSocket", (0, 0.4, 0.43), (0.34, 0.2, 0.04), STEEL_D, 0.01, 1, s)
    return s


# ---------- детали (строятся в своих осях, потом расставляются копиями) ----------
def part_battery(p):
    box("Case", (0, -0.04, 0), (0.56, 0.42, 0.19), BAT, 0.03, 2, p)
    box("Cap", (0, 0.205, 0), (0.6, 0.08, 0.2), DARK, 0.02, 1, p)
    box("Label", (0, -0.03, -0.097), (0.46, 0.12, 0.005), BAT_STRIPE, 0, 1, p)
    box("Bolt_Sign_A", (0.02, -0.0, -0.1), (0.03, 0.08, 0.004), DARK, 0, 1, p, rot=(0, 0.5, 0))
    cyl("Terminal_Plus", (-0.17, 0.27, 0), 0.035, 0.05, "y", RED, 8, 0, p)
    cyl("Terminal_Minus", (0.17, 0.27, 0), 0.035, 0.05, "y", DARK, 8, 0, p)
    box("Grip", (0, 0.255, 0), (0.18, 0.03, 0.06), RUBBER, 0.01, 1, p)


def part_cooler(p):
    box("Base", (0, -0.06, 0), (0.32, 0.13, 0.22), ALU, 0.015, 1, p)
    for i in range(6):
        box(f"Fin_{i}", (-0.135 + i * 0.054, 0.06, 0), (0.022, 0.12, 0.22), ALU, 0.004, 1, p)
    cyl("Fan_Ring", (0, -0.06, 0.112), 0.085, 0.012, "z", TEAL, 14, 0, p)
    cyl("Fan_Hub", (0, -0.06, 0.118), 0.025, 0.012, "z", DARK, 8, 0, p)
    for k in range(4):
        a = k * pi / 2 + 0.3
        box(f"Blade_{k}", (0.045 * math.cos(a), -0.06 + 0.045 * math.sin(a), 0.116), (0.06, 0.022, 0.004), DARK, 0, 1, p,
            rot=(0, -a, 0))


def part_drive(p):
    cyl("Motor", (-0.02, 0.01, 0), 0.07, 0.22, "x", DRIVE, 12, 0.01, p)
    for x in (-0.09, 0.05):
        cyl(f"Coil_{x}", (x, 0.01, 0), 0.074, 0.03, "x", COPPER, 12, 0, p)
    box("Mount", (-0.02, -0.07, 0), (0.26, 0.03, 0.12), STEEL_D, 0.008, 1, p)
    cyl("Shaft", (0.13, 0.01, 0), 0.018, 0.08, "x", METAL, 8, 0, p)
    cyl("Gear", (0.165, 0.01, 0), 0.045, 0.025, "x", BRASS, 10, 0, p)
    box("Plug", (-0.13, 0.04, 0), (0.03, 0.04, 0.05), DARK, 0.005, 1, p)


def part_tester(p):
    box("Body", (0, 0, 0), (0.34, 0.11, 0.25), ORANGE, 0.035, 2, p)
    box("Face", (0, 0.055, 0.005), (0.28, 0.01, 0.2), DARK, 0.01, 1, p)
    box("Display", (-0.04, 0.062, 0.05), (0.17, 0.006, 0.07), LCD, 0.004, 1, p)
    cyl("Dial", (0.06, 0.07, -0.05), 0.045, 0.025, "y", STEEL_D, 10, 0, p)
    box("Dial_Mark", (0.06, 0.084, -0.075), (0.01, 0.004, 0.03), YEL2, 0, 1, p)
    for x, m in ((-0.1, RED), (-0.05, DARK)):
        cyl(f"Jack_{x}", (x, 0.064, -0.07), 0.013, 0.01, "y", m, 8, 0, p)
    cyl("Probe_Pen", (0.3, -0.03, 0.02), 0.016, 0.18, "x", RED, 8, 0, p)
    cyl("Probe_Tip", (0.405, -0.03, 0.02), 0.006, 0.05, "x", METAL, 6, 0, p)
    cyl("Probe_Cable", (0.185, -0.03, 0.02), 0.008, 0.06, "x", RUBBER, 6, 0, p)


def part_button(p):
    box("Base", (0, -0.035, 0), (0.4, 0.08, 0.4), YEL, 0.02, 1, p)
    for i in range(4):
        box(f"Stripe_{i}", (-0.15 + i * 0.1, -0.035, -0.201), (0.045, 0.08, 0.005), STRIPE, 0, 1, p, rot=(0, 0.6, 0))
    box("Collar", (0, 0.02, 0), (0.3, 0.03, 0.3), DARK, 0.02, 1, p)
    cyl("Stem", (0, 0.05, 0), 0.1, 0.04, "y", DARK, 14, 0, p)
    cyl("Cap", (0, 0.085, 0), 0.14, 0.04, "y", RED, 16, 0.012, p)
    text("Label", "ТЕСТ", (0, -0.035, -0.206), 0.06, YEL2, p, extrude=0.002)


def part_crate(p):
    box("Core", (0, 0, 0), (0.37, 0.37, 0.37), CRATE, 0.01, 1, p)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"Post_{sx}_{sz}", (0.18 * sx, 0, 0.18 * sz), (0.05, 0.4, 0.05), WOOD_D, 0.008, 1, p)
    for y in (-0.18, 0.18):
        for sz in (-1, 1):
            box(f"RailX_{y}_{sz}", (0, y, 0.18 * sz), (0.4, 0.05, 0.05), WOOD_D, 0.008, 1, p)
            box(f"RailZ_{y}_{sz}", (0.18 * sz, y, 0), (0.05, 0.05, 0.4), WOOD_D, 0.008, 1, p)
    text("Stencil", "ГРУЗ", (0, 0.02, -0.188), 0.07, WOOD_D, p, extrude=0.002)


def make_part(name, builder):
    coll = bpy.data.collections.new("Part_" + name)
    bpy.data.collections["Parts_Library"].children.link(coll)
    root = bpy.data.objects.new(name + "_Model", None)
    coll.objects.link(root)
    before = set(bpy.data.objects)
    builder(root)
    for o in set(bpy.data.objects) - before:
        for c in o.users_collection:
            c.objects.unlink(o)
        coll.objects.link(o)
    return coll


def place(coll, name, c, rot_unity_x=0.0, parent=None):
    e = bpy.data.objects.new(name, None)
    e.instance_type = "COLLECTION"
    e.instance_collection = coll
    COL.objects.link(e)
    if parent:
        e.parent = parent
    e.location = ub(*c)
    e.rotation_euler = (-math.radians(rot_unity_x), 0, 0)
    return e


# ---------- верстак ----------
def build_workbench():
    w = group("Workbench_Visual")
    for i in range(6):
        z = -1.25 + i * 0.5
        box(f"Plank_{i}", (0, 0.05, z), (5.0, 0.2, 0.48), WOOD if i % 2 == 0 else WOOD2, 0.015, 1, w)
    box("Apron_Front", (0, -0.12, -1.47), (4.9, 0.18, 0.06), WOOD_D, 0.01, 1, w)
    box("Apron_Back", (0, -0.12, 1.47), (4.9, 0.18, 0.06), WOOD_D, 0.01, 1, w)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(f"Leg_{sx}_{sz}", (2.3 * sx, -1.8, 1.3 * sz), (0.26, 3.3, 0.26), WOOD_D, 0.02, 1, w)
    box("Shelf", (0, -2.9, 0), (4.5, 0.12, 2.6), WOOD2, 0.01, 1, w)
    for sx in (-1, 1):  # ящики спереди
        box(f"Drawer_Case_{sx}", (1.4 * sx, -0.55, -1.2), (1.6, 0.7, 0.5), WOOD, 0.01, 1, w)
        for k in range(2):
            y = -0.38 - k * 0.34
            box(f"Drawer_{sx}_{k}", (1.4 * sx, y, -1.46), (1.5, 0.3, 0.04), WOOD2, 0.012, 1, w)
            box(f"Drawer_Handle_{sx}_{k}", (1.4 * sx, y, -1.5), (0.3, 0.05, 0.04), METAL, 0.01, 1, w)
    # тиски
    v = group("Vise", (-2.12, 0.15, 1.22), parent=w)
    box("Base", (0, 0.06, 0), (0.42, 0.12, 0.4), TEAL, 0.02, 1, v)
    box("Jaw_Back", (0, 0.24, 0.12), (0.4, 0.24, 0.1), TEAL, 0.02, 1, v)
    box("Jaw_Front", (0, 0.22, -0.08), (0.4, 0.2, 0.1), TEAL, 0.02, 1, v)
    cyl("Screw", (0, 0.2, -0.25), 0.025, 0.26, "z", METAL, 8, 0, v)
    cyl("Lever", (0, 0.2, -0.38), 0.015, 0.36, "x", METAL, 6, 0, v)
    # кружка
    m = group("Mug", (2.3, 0.15, -1.22), parent=w)
    tube("Cup", (0, 0, 0), 0.15, 0.125, 0.34, 0.05, MUG, 18, m)
    cyl("Coffee", (0, 0.27, 0), 0.124, 0.01, "y", COFFEE, 18, 0, m)
    torus("Handle", (0.19, 0.18, 0), 0.075, 0.022, MUG, 16, 8, m)
    # лоток с винтами
    t = group("Screw_Tray", (-0.55, 0.15, 1.25), parent=w)
    box("Tray", (0, 0.04, 0), (0.44, 0.08, 0.28), STEEL_D, 0.01, 1, t)
    for i in range(9):
        cyl(f"Screw_{i}", (-0.15 + (i % 5) * 0.075, 0.085, -0.06 + (i // 5) * 0.11), 0.018, 0.02, "y", METAL, 6, 0, t)
    # чертёж
    b = group("Blueprint", (0.7, 0.152, -1.15), parent=w, rot=(0, 0, 0.08))
    box("Sheet", (0, 0, 0), (0.9, 0.004, 0.55), BLUEPRINT, 0, 1, b)
    for i, (x, z, sx, sz) in enumerate(((0, 0.15, 0.5, 0.01), (-0.2, 0, 0.01, 0.3), (0.2, -0.05, 0.25, 0.18), (-0.05, -0.18, 0.4, 0.01))):
        box(f"Line_{i}", (x, 0.003, z), (sx, 0.002, sz), BP_LINE, 0, 1, b)
    # отвёртка на столе
    s = group("Screwdriver", (-0.95, 0.15, -1.28), parent=w, rot=(0, 0, 0.4))
    cyl("Handle", (0, 0.04, 0), 0.04, 0.22, "x", RED, 8, 0.005, s)
    cyl("Shaft", (0.2, 0.04, 0), 0.01, 0.2, "x", METAL, 6, 0, s)
    return w


# ---------- комната ----------
# Гараж большой: при виде сзади камера встаёт на z = +5, поэтому стены стоят на z = ±7.5.
FLOOR_Y, BACK_Z, FRONT_Z, SIDE_X = -3.45, 7.5, -7.5, 7.5


def build_room():
    r = group("Room")
    box("Floor", (0, FLOOR_Y - 0.05, 0), (16, 0.1, 16), FLOOR, 0, 1, r)
    for i in range(-7, 8):  # швы досок пола
        box(f"Floor_Seam_{i}", (i * 1.05, FLOOR_Y + 0.002, 0), (0.03, 0.004, 16), WOOD_D, 0, 1, r)
    box("Ceiling", (0, 7.0, 0), (16, 0.1, 16), WOOD_D, 0, 1, r)
    for z in (-4.5, 0, 4.5):
        box(f"Beam_{z}", (0, 6.75, z), (16, 0.4, 0.35), WOOD, 0.02, 1, r)
    for name, c, s in (("Wall_Back", (0, 1.8, BACK_Z + 0.05), (16, 10.5, 0.1)),
                       ("Wall_Front", (0, 1.8, FRONT_Z - 0.05), (16, 10.5, 0.1)),
                       ("Wall_Left", (-SIDE_X - 0.05, 1.8, 0), (0.1, 10.5, 16)),
                       ("Wall_Right", (SIDE_X + 0.05, 1.8, 0), (0.1, 10.5, 16))):
        box(name, c, s, WALL, 0, 1, r)
    box("Panel_Back", (0, -1.9, BACK_Z - 0.01), (15, 3.1, 0.06), WALL_LOW, 0.01, 1, r)
    box("Panel_Front", (0, -1.9, FRONT_Z + 0.01), (15, 3.1, 0.06), WALL_LOW, 0.01, 1, r)
    box("Panel_Left", (-SIDE_X + 0.01, -1.9, 0), (0.06, 3.1, 15), WALL_LOW, 0.01, 1, r)
    box("Panel_Right", (SIDE_X - 0.01, -1.9, 0), (0.06, 3.1, 15), WALL_LOW, 0.01, 1, r)
    W = BACK_Z - 0.05

    # задняя стена: перфопанель с инструментами
    pb = group("Pegboard", (0, 1.35, W), parent=r)
    box("Board", (0, 0, 0), (6.2, 2.5, 0.05), PEG, 0.01, 1, pb)
    box("Frame_Top", (0, 1.28, -0.02), (6.3, 0.08, 0.06), WOOD_D, 0.01, 1, pb)
    box("Frame_Bottom", (0, -1.28, -0.02), (6.3, 0.08, 0.06), WOOD_D, 0.01, 1, pb)
    for ix in range(-14, 15):
        for iy in range(-5, 6):
            if (ix + iy) % 2 == 0:
                box(f"Hole_{ix}_{iy}", (ix * 0.2, iy * 0.2, -0.026), (0.03, 0.03, 0.002), WOOD_D, 0, 1, pb)

    def wrench(x, y, a, s=1.0):
        g = group(f"Wrench_{x}", (x, y, -0.06), parent=pb, rot=(0, a, 0))
        box("Handle", (0, 0, 0), (0.09 * s, 0.75 * s, 0.03), METAL, 0.01, 1, g)
        cyl("Head", (0, 0.44 * s, 0), 0.11 * s, 0.035, "z", METAL, 8, 0, g)
        box("Notch", (0, 0.5 * s, -0.005), (0.07 * s, 0.12 * s, 0.05), PEG, 0, 1, g)
    for k, s in enumerate((1.0, 0.88, 0.76, 0.64)):
        wrench(-2.7 + k * 0.28, 0.15 - k * 0.05, 0.12, s)
    h = group("Hammer", (-1.3, 0.05, -0.07), parent=pb, rot=(0, -0.1, 0))
    box("Handle", (0, -0.1, 0), (0.08, 0.9, 0.06), WOOD, 0.01, 1, h)
    box("Head", (0, 0.4, 0), (0.42, 0.13, 0.12), STEEL_D, 0.01, 1, h)
    for i, (x, m) in enumerate(((-0.6, RED), (-0.35, YEL), (-0.1, TEAL), (0.15, TOOLRED), (0.4, BAT))):
        cyl(f"Driver_Handle_{i}", (x, 0.45, -0.08), 0.055, 0.28, "y", m, 8, 0.005, pb)
        cyl(f"Driver_Shaft_{i}", (x, 0.1, -0.08), 0.013, 0.42, "y", METAL, 6, 0, pb)
    pl = group("Pliers", (0.95, 0.1, -0.06), parent=pb)
    for k, a in enumerate((0.18, -0.18)):
        box(f"Jaw_{k}", (0, 0.24, 0), (0.06, 0.26, 0.025), STEEL_D, 0.005, 1, pl, rot=(0, a * 0.4, 0))
        box(f"Grip_{k}", (0.07 * (1 if k else -1), -0.14, 0), (0.06, 0.48, 0.035), TOOLRED, 0.01, 1, pl, rot=(0, a, 0))
    sw = group("Saw", (1.75, -0.1, -0.06), parent=pb, rot=(0, 0.05, 0))
    box("Blade", (0, 0.35, 0), (0.34, 1.05, 0.012), METAL, 0, 1, sw)
    box("Grip", (0, -0.3, 0), (0.22, 0.34, 0.06), WOOD, 0.02, 1, sw)
    cyl("Tape", (2.45, -0.6, -0.09), 0.16, 0.08, "z", YEL, 12, 0.01, pb)
    cyl("Wire_Coil", (2.45, 0.55, -0.09), 0.22, 0.07, "z", RED, 12, 0.01, pb)
    cyl("Wire_Coil_2", (0.3, -0.75, -0.09), 0.18, 0.07, "z", TEAL, 12, 0.01, pb)

    # задняя стена: полка, окно, плакат, часы, гирлянда
    sh = group("Shelf", (0, 2.95, W - 0.28), parent=r)
    box("Board", (0, 0, 0), (6.2, 0.08, 0.5), WOOD_D, 0.01, 1, sh)
    for x in (-2.8, 2.8):
        box(f"Bracket_{x}", (x, -0.15, 0.15), (0.06, 0.3, 0.2), STEEL_D, 0.01, 1, sh)
    for i, (x, rr, hh, m) in enumerate(((-2.6, 0.16, 0.36, TEAL), (-2.2, 0.13, 0.28, RED), (-1.85, 0.17, 0.4, YEL))):
        cyl(f"Can_{i}", (x, 0.04 + hh / 2, 0), rr, hh, "y", m, 10, 0.01, sh)
    box("Toolbox", (-0.9, 0.2, 0), (0.8, 0.34, 0.36), TOOLRED, 0.03, 1, sh)
    box("Toolbox_Handle", (-0.9, 0.41, 0), (0.34, 0.06, 0.06), DARK, 0.01, 1, sh)
    box("Box", (0.3, 0.24, 0), (0.7, 0.4, 0.42), CARDBOARD, 0.01, 1, sh)
    ball("Old_Head", (1.3, 0.22, 0), 0.19, YEL, 1, sh, scale=(1.2, 0.9, 1.0))
    for sx in (-1, 1):
        ball(f"Old_Eye_{sx}", (1.3 + 0.08 * sx, 0.25, -0.17), 0.04, SCREEN, 1, sh)
    cyl("Pot", (2.4, 0.15, 0), 0.15, 0.24, "y", POT, 10, 0.01, sh, r2=0.11)
    for k in range(6):
        a = k * 1.05
        ball(f"Leaf_{k}", (2.4 + 0.12 * math.cos(a), 0.4 + 0.05 * (k % 3), 0.12 * math.sin(a)), 0.11, PLANT, 0, sh,
             scale=(1.0, 1.4, 0.8))
    wn = group("Window", (-5.2, 1.45, W - 0.02), parent=r)
    box("Glass", (0, 0, 0.02), (2.3, 2.0, 0.02), SKY, 0, 1, wn)
    for part in (("Top", 0, 1.03, 2.46, 0.1), ("Bottom", 0, -1.03, 2.46, 0.1), ("Left", -1.18, 0, 0.1, 2.16),
                 ("Right", 1.18, 0, 0.1, 2.16), ("MidV", 0, 0, 0.07, 2.0), ("MidH", 0, 0, 2.3, 0.07)):
        box("Frame_" + part[0], (part[1], part[2], -0.03), (part[3], part[4], 0.1), WOOD_D, 0.01, 1, wn)
    box("Sill", (0, -1.1, -0.14), (2.6, 0.07, 0.32), WOOD_D, 0.01, 1, wn)
    ps = group("Poster", (5.0, 1.4, W - 0.02), parent=r, rot=(0, -0.03, 0))
    box("Paper", (0, 0, 0), (1.7, 2.35, 0.01), PAPER, 0, 1, ps)
    box("Print", (0, 0.12, -0.006), (1.45, 1.55, 0.004), BLUEPRINT, 0, 1, ps)
    text("Title", "ROBTAIL", (0, -0.86, -0.01), 0.25, RED, ps, extrude=0.003)
    text("Sub", "РЕМОНТ РОБОТОВ", (0, -1.04, -0.01), 0.09, DARK, ps, extrude=0.002)
    for i, (x, y, sx, sy) in enumerate(((0, 0.55, 0.44, 0.27), (0, 0.12, 0.56, 0.5), (-0.39, 0.14, 0.1, 0.36),
                                         (0.39, 0.14, 0.1, 0.36), (-0.2, -0.3, 0.17, 0.15), (0.2, -0.3, 0.17, 0.15))):
        box(f"Robot_Line_{i}", (x, y, -0.01), (sx, sy, 0.003), BP_LINE, 0, 1, ps)
    n = 30
    for i in range(n):
        x = -7.0 + 14.0 * i / (n - 1)
        y = 3.35 - 0.3 * (1 - (x / 7.0) ** 2) - 0.08 * math.sin(i * 1.7) ** 2
        ball(f"Bulb_{i}", (x, y, W - 0.1), 0.05, BULB, 1, r)

    # вдоль задней стены — низкая стойка с хламом
    bc = group("Back_Counter", (0, FLOOR_Y, BACK_Z - 0.75), parent=r)
    box("Top", (0, 3.0, 0), (12.0, 0.15, 1.3), WOOD, 0.02, 1, bc)
    box("Body", (0, 1.5, 0.05), (11.8, 2.85, 1.2), WOOD_D, 0.02, 1, bc)
    for k in range(6):
        x = -5.0 + k * 2.0
        box(f"Door_{k}", (x, 1.5, -0.57), (1.85, 2.5, 0.05), WOOD2, 0.015, 1, bc)
        box(f"Knob_{k}", (x + 0.7, 1.9, -0.62), (0.08, 0.25, 0.05), METAL, 0.01, 1, bc)
    rd = group("Radio", (-3.2, 3.08, 0), parent=bc, rot=(0, 0, 0.12))
    box("Case", (0, 0.35, 0), (1.1, 0.7, 0.45), TEAL, 0.06, 2, rd)
    cyl("Speaker", (-0.22, 0.35, -0.23), 0.2, 0.02, "z", DARK, 14, 0, rd)
    box("Dial", (0.3, 0.45, -0.23), (0.35, 0.15, 0.02), AMBER, 0.01, 1, rd)
    cyl("Antenna", (0.4, 0.95, 0), 0.015, 0.6, "y", METAL, 6, 0, rd, rot=(0, 0, -0.4))
    box("Crate_1", (2.6, 3.45, 0), (0.9, 0.75, 0.9), CRATE, 0.02, 1, bc)
    box("Crate_2", (3.5, 3.33, 0.1), (0.7, 0.5, 0.7), CARDBOARD, 0.01, 1, bc)
    box("Spare_Track", (0.8, 3.2, 0), (1.5, 0.28, 0.35), RUBBER, 0.12, 2, bc)
    for k in range(3):
        cyl(f"Bolt_Jar_{k}", (-1.2 + k * 0.4, 3.25, 0.1), 0.12, 0.35, "y", SKY if False else ALU, 10, 0.01, bc)

    # передняя стена (видна при виде сзади): дверь, часы, шкаф, вешалка
    F = FRONT_Z + 0.05
    dr = group("Door", (2.6, FLOOR_Y, F), parent=r)
    box("Slab", (0, 3.0, 0.03), (2.4, 6.0, 0.08), WOOD2, 0.02, 1, dr)
    for y in (1.6, 4.4):
        box(f"Inset_{y}", (0, y, 0.08), (1.8, 2.1, 0.03), WOOD, 0.02, 1, dr)
    box("Frame_L", (-1.28, 3.1, 0.03), (0.16, 6.2, 0.14), WOOD_D, 0.01, 1, dr)
    box("Frame_R", (1.28, 3.1, 0.03), (0.16, 6.2, 0.14), WOOD_D, 0.01, 1, dr)
    box("Frame_T", (0, 6.15, 0.03), (2.72, 0.16, 0.14), WOOD_D, 0.01, 1, dr)
    ball("Knob", (0.9, 3.0, 0.15), 0.09, BRASS, 1, dr)
    box("Sign", (0, 5.0, 0.11), (1.2, 0.4, 0.02), PAPER, 0.01, 1, dr)
    text("Sign_Text", "ОТКРЫТО", (0, 5.0, 0.125), 0.16, RED, dr, rot=(pi / 2, 0, pi), extrude=0.003)
    ck = group("Clock", (-2.2, 2.6, F + 0.03), parent=r)
    cyl("Face", (0, 0, 0), 0.6, 0.06, "z", PAPER, 24, 0, ck)
    cyl("Rim", (0, 0, -0.02), 0.66, 0.08, "z", DARK, 24, 0, ck)
    box("Hand_H", (0.12, 0.08, 0.04), (0.28, 0.05, 0.01), DARK, 0, 1, ck, rot=(0, -0.6, 0))
    box("Hand_M", (-0.05, 0.2, 0.045), (0.04, 0.42, 0.01), DARK, 0, 1, ck, rot=(0, -0.2, 0))
    cb = group("Cabinet", (-5.0, FLOOR_Y, F + 0.6), parent=r)
    box("Body", (0, 2.4, 0), (2.6, 4.8, 1.1), WALL_LOW, 0.03, 1, cb)
    for k in range(2):
        box(f"Door_{k}", (-0.64 + k * 1.28, 2.4, 0.56), (1.22, 4.5, 0.04), WALL_LOW, 0.02, 1, cb)
        box(f"Handle_{k}", (-0.12 + k * 0.24, 2.6, 0.6), (0.06, 0.5, 0.05), METAL, 0.01, 1, cb)
    box("Box_Top", (0.3, 5.1, 0), (1.2, 0.6, 0.9), CARDBOARD, 0.01, 1, cb)
    hk = group("Coat_Hooks", (5.2, 2.0, F + 0.04), parent=r)
    box("Rail", (0, 0, 0), (2.2, 0.18, 0.06), WOOD_D, 0.01, 1, hk)
    for k in range(4):
        cyl(f"Hook_{k}", (-0.8 + k * 0.53, 0, 0.1), 0.03, 0.18, "z", BRASS, 6, 0, hk)
    box("Apron", (-0.53, -0.9, 0.12), (0.7, 1.6, 0.04), TEAL, 0.03, 1, hk)
    box("Apron_Pocket", (-0.53, -1.25, 0.15), (0.45, 0.35, 0.02), TEAL, 0.01, 1, hk)
    cyl("Helmet", (0.53, -0.25, 0.22), 0.28, 0.22, "y", YEL, 12, 0.03, hk, r2=0.22)
    box("Calendar", (-0.4, 1.4, 0.0), (0.9, 1.1, 0.01), PAPER, 0, 1, hk)
    box("Calendar_Top", (-0.4, 1.85, 0.01), (0.9, 0.22, 0.012), RED, 0, 1, hk)

    # по бокам: шкаф для инструмента, стеллаж, бочка, ящики
    tc = group("Tool_Chest", (6.3, FLOOR_Y, 4.2), parent=r, rot=(0, 0, pi / 2))
    box("Body", (0, 1.7, 0), (1.6, 3.3, 1.0), TOOLRED, 0.03, 1, tc)
    for k in range(5):
        y = 3.0 - k * 0.6
        box(f"Drawer_{k}", (0, y, -0.51), (1.48, 0.5, 0.03), TOOLRED, 0.01, 1, tc)
        box(f"Handle_{k}", (0, y + 0.12, -0.54), (1.1, 0.05, 0.04), METAL, 0.01, 1, tc)
    for x in (-0.65, 0.65):
        cyl(f"Wheel_{x}", (x, 0.08, -0.35), 0.09, 0.08, "x", RUBBER, 8, 0, tc)
    st = group("Shelving", (-6.5, FLOOR_Y, 0.5), parent=r, rot=(0, 0, -pi / 2))
    for x in (-1.2, 1.2):
        for z in (-0.45, 0.45):
            box(f"Post_{x}_{z}", (x, 3.2, z), (0.07, 6.4, 0.07), STEEL_D, 0.01, 1, st)
    for k, y in enumerate((0.4, 2.0, 3.6, 5.2)):
        box(f"Shelf_{k}", (0, y, 0), (2.5, 0.06, 1.0), STEEL_D, 0.01, 1, st)
    box("Crate_A", (-0.5, 2.38, 0), (0.75, 0.7, 0.75), CARDBOARD, 0.01, 1, st)
    box("Crate_B", (0.45, 2.27, 0.05), (0.6, 0.48, 0.65), CARDBOARD, 0.01, 1, st)
    ball("Old_Robot_Head", (0.3, 3.95, 0), 0.3, YEL, 1, st, scale=(1.2, 0.9, 1.0))
    cyl("Spare_Wheel", (-0.5, 4.0, 0), 0.32, 0.18, "z", RUBBER, 12, 0.02, st)
    cyl("Spare_Wheel_2", (0.5, 0.75, 0), 0.32, 0.18, "z", RUBBER, 12, 0.02, st)
    cyl("Barrel", (-5.5, FLOOR_Y + 0.9, -3.5), 0.6, 1.8, "y", TEAL, 14, 0.02, r)
    for y in (0.4, 1.4):
        cyl(f"Barrel_Ring_{y}", (-5.5, FLOOR_Y + y, -3.5), 0.62, 0.08, "y", DARK, 14, 0, r)
    box("Floor_Crate_1", (4.8, FLOOR_Y + 0.6, -3.8), (1.2, 1.2, 1.2), CRATE, 0.02, 1, r)
    box("Floor_Crate_2", (5.4, FLOOR_Y + 1.6, -3.6), (0.8, 0.8, 0.8), CARDBOARD, 0.01, 1, r, rot=(0, 0, 0.3))

    # подвесная лампа над верстаком
    lp = group("Hanging_Lamp", (0.2, 4.6, 0.1), parent=r)
    cyl("Cord", (0, 1.2, 0), 0.015, 2.4, "y", DARK, 6, 0, lp)
    cyl("Shade", (0, 0, 0), 0.75, 0.5, "y", TEAL, 16, 0.01, lp, r2=0.18)
    ball("Bulb", (0, -0.18, 0), 0.16, BULB, 2, lp)
    return r


# ---------- сборка сцены (расстановка как в заказе 8) ----------
lib = bpy.data.collections.new("Parts_Library")
scene.collection.children.link(lib)
lib.hide_render = True
lib.hide_viewport = True
P = {n: make_part(n, f) for n, f in (("Battery", part_battery), ("Cooler", part_cooler), ("Drive", part_drive),
                                     ("Tester", part_tester), ("TestButton", part_button), ("Crate", part_crate))}

robot = group("Robot", (0, 0.15, 0))
build_robot(robot)
arm = group("Arm", (0.75, 0.9, -0.1), parent=robot)
build_arm(arm)
front_cover = group("ServiceCover", (0, 0.7, -0.4), parent=robot)
build_front_cover(front_cover)
rear_cover = group("RearServiceCover", (0, 0.72, 0.62), parent=robot)
build_rear_cover(rear_cover)
build_sockets(robot)

place(P["Battery"], "PowerModule", (0, 0.7, -0.25), 0, robot)
for i, (x, z) in enumerate(((1.35, 0.2), (2.05, 0.2), (1.45, -0.62))):
    place(P["Battery"], f"Battery_Spare_{i + 1}", (x, 0.1, z), 90, robot)
place(P["Cooler"], "Cooler_Installed", (0, 0.72, 0.45), 0, robot)
for i, (x, z) in enumerate(((1.45, 0.72), (0.79, 1.05), (2.05, 1.0))):
    place(P["Cooler"], f"Cooler_Spare_{i + 1}", (x, 0.125, z), 0, robot)
place(P["Drive"], "Drive_Installed", (0, 0.4, 0.45), 0, robot)
place(P["Drive"], "Drive_Spare_1", (0.2, 0.095, 1.25), 0, robot)
place(P["Crate"], "CargoBox", (0.75, 0.2, -0.35), 0, robot)
place(P["Tester"], "Tester", (-1.75, 0.21, -1.2), 0)
place(P["TestButton"], "TestButton", (-2.0, 0.22, 0.4), 0)
workbench_root = build_workbench()
room_root = build_room()

# ---------- свет ----------
def light(name, kind, c, power, color, size=1.0, rot=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy = power
    ld.color = color
    if kind == "AREA":
        ld.size = size
    elif kind in ("POINT", "SPOT"):
        ld.shadow_soft_size = size
    o = bpy.data.objects.new(name, ld)
    COL.objects.link(o)
    o.location = ub(*c)
    if rot:
        o.rotation_euler = rot
    return o

light("Lamp_Key", "SPOT", (0.2, 4.35, 0.1), 3800, (1.0, 0.78, 0.55), 0.3, rot=(0, 0, 0)).data.spot_size = math.radians(110)
light("Window_Light", "AREA", (-5.2, 1.5, 7.0), 900, (1.0, 0.65, 0.45), 1.8, rot=(-pi / 2, 0, 0))
light("Fill", "AREA", (0, 4.0, -6.0), 1400, (0.75, 0.82, 1.0), 6.0, rot=(math.radians(-60), 0, 0))
light("Garland_Glow", "AREA", (0, 3.0, 6.8), 300, (1.0, 0.7, 0.4), 10.0, rot=(math.radians(-100), 0, 0))
light("Wall_Wash", "AREA", (0, 5.2, -0.6), 2600, (1.0, 0.8, 0.6), 9.0, rot=(math.radians(35), 0, 0))

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (*srgb(0.2, 0.16, 0.13), 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9

# ---------- камеры ----------
def camera(name, c, rot=None, target=None, fov=50):
    cd = bpy.data.cameras.new(name)
    cd.sensor_fit = "VERTICAL"
    cd.angle_y = math.radians(fov)
    o = bpy.data.objects.new(name, cd)
    COL.objects.link(o)
    o.location = ub(*c)
    if rot:
        o.rotation_euler = rot
    if target:
        t = group(name + "_Target", target)
        con = o.constraints.new("TRACK_TO")
        con.target = t
        con.track_axis = "TRACK_NEGATIVE_Z"
        con.up_axis = "UP_Y"
    return o

cam_game = camera("Cam_Game", (0, 3, -5), rot=(math.radians(90 - 25.4), 0, 0), fov=50)
cam_rear = camera("Cam_Rear", (0, 3, 5), rot=(math.radians(90 - 25.4), 0, pi), fov=50)
cam_hero = camera("Cam_Hero", (2.9, 1.7, -3.7), target=(0.2, 1.0, 0.0), fov=38)

# ---------- рендер ----------
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 1600
scene.render.resolution_y = 900
try:
    scene.eevee.taa_render_samples = 64
except Exception:
    pass
for attr, val in (("use_shadows", True), ("use_raytracing", True), ("use_gtao", True)):
    try:
        setattr(scene.eevee, attr, val)
    except Exception:
        pass
try:
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass
scene.view_settings.exposure = 0.6



MODE = ARGS[1] if len(ARGS) > 1 else "concept"   # concept | fbx | artbook | char_main | mug


# ---------- рендеры для кей-арта и артбука ----------
def set_state(lift=0.0, front_open=False, rear_open=False):
    arm.location = ub(0.75, 0.9 + lift, -0.1)
    crate = bpy.data.objects["CargoBox"]
    crate.location = ub(0.75, 0.2 + lift, -0.35)
    if front_open:
        front_cover.location = ub(-1.4, 0.04, -0.55)
        front_cover.rotation_euler = (-pi / 2, 0, 0.25)
    else:
        front_cover.location = ub(0, 0.7, -0.4)
        front_cover.rotation_euler = (0, 0, 0)
    if rear_open:
        rear_cover.location = ub(-1.42, 0.09, 0.63)
        rear_cover.rotation_euler = (-pi / 2, 0, -0.2)
    else:
        rear_cover.location = ub(0, 0.72, 0.62)
        rear_cover.rotation_euler = (0, 0, 0)


def shot(fname, pos, target, fov, w, h, samples=96, **state):
    set_state(**state)
    cam = camera("Cam_" + fname, pos, target=target, fov=fov)
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = w, h
    try:
        scene.eevee.taa_render_samples = samples
    except Exception:
        pass
    scene.render.filepath = os.path.join(OUT, fname + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", fname)


if MODE == "char_main":
    shot("char_main", (2.35, 1.55, -3.3), (0.1, 1.0, 0.0), 36, 1200, 901, 128)
if MODE == "artbook":
    shot("keyart", (2.45, 1.05, -3.05), (0.25, 1.05, -0.1), 40, 2200, 1494, 128, lift=0.5, front_open=True)
    shot("overview", (-6.6, 5.0, -6.8), (0.6, -0.6, 1.6), 62, 1500, 1003)
    shot("environment", (-4.6, 1.7, -2.4), (-0.6, 0.5, 4.5), 52, 1200, 1065)
    shot("obj_robot", (2.2, 1.25, -2.9), (0.15, 1.0, 0.0), 24, 1400, 495)
    shot("obj_batteries", (1.75, 1.15, -1.75), (1.72, 0.25, -0.05), 22, 1400, 495)
    shot("obj_station", (-1.25, 0.95, -2.55), (-1.85, 0.3, -0.45), 24, 1400, 495)
    shot("obj_decor", (-1.6, 0.9, 3.2), (-2.3, 0.15, 7.0), 26, 1400, 495)
    shot("char_main", (2.35, 1.55, -3.3), (0.1, 1.0, 0.0), 36, 1200, 901, 128)
    shot("char_front", (0.35, 1.0, -2.6), (-0.15, 0.75, -0.3), 13, 1400, 383, front_open=True)
    shot("char_rear", (-0.35, 0.95, 2.6), (-0.1, 0.62, 0.4), 13, 1400, 383, rear_open=True)


# ---------- выгрузка FBX для Unity ----------
# Игровые детали — по одному мешу на файл (на них висят коллайдеры и скрипты).
# Верстак и комната — отдельными объектами с иерархией, как в этой сцене.
def export_fbx(folder):
    from mathutils import Matrix
    os.makedirs(folder, exist_ok=True)
    lib.hide_viewport = False
    for ch in lib.children:
        ch.hide_viewport = False
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    # Оси переводит сам Unity (Bake Axis Conversion), поэтому сцена выгружается как есть.
    R = Matrix.Identity(4)

    def tree(root):
        return [o for o in root.children_recursive if o.type in ("MESH", "FONT", "EMPTY") and o.instance_type != "COLLECTION"]

    rb = bpy.data.objects["Body_Visual"]
    specs = [(n, bpy.data.objects[n + "_Model"], list(bpy.data.collections["Part_" + n].all_objects), True, None)
             for n in ("Battery", "Cooler", "Drive", "Tester", "TestButton", "Crate")]
    specs += [("Robot_Body", robot, tree(rb), True, Matrix.Translation(ub(0, 0.85, 0.1))),
              ("Robot_Arm", arm, tree(arm), True, None),
              ("Robot_FrontCover", front_cover, tree(front_cover), True, None),
              ("Robot_RearCover", rear_cover, tree(rear_cover), True, None),
              ("Workbench", workbench_root, tree(workbench_root), False, Matrix.Identity(4)),
              ("Workshop_Room", room_root, tree(room_root), False, Matrix.Identity(4))]
    sources = {n: [o for o in objs] for n, _, objs, _, _ in specs}
    for o in list(bpy.data.objects):
        o.name = o.name + "~src"
    clean = lambda o: o.name[:-4]

    for name, root, objs, joined, pivot in specs:
        coll = bpy.data.collections.new("EXP_" + name)
        scene.collection.children.link(coll)
        inv = pivot.inverted() if pivot is not None else root.matrix_world.inverted()
        made = {}
        def depth(x):
            d = 0
            while x.parent is not None:
                d, x = d + 1, x.parent
            return d
        ordered = sorted(objs, key=depth)
        for o in ordered:
            if o.type == "EMPTY":
                if joined:
                    continue
                n = bpy.data.objects.new(clean(o), None)
            else:
                me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
                me.name = clean(o)
                n = bpy.data.objects.new(clean(o), me)
            coll.objects.link(n)
            made[o] = n
        for o, n in made.items():
            n.matrix_world = R @ inv @ o.matrix_world
        if not joined:
            for o, n in made.items():
                if o.parent in made:
                    mw = n.matrix_world.copy()
                    n.parent = made[o.parent]
                    n.matrix_world = mw
        else:
            parts = list(made.values())
            target = parts[0]
            with bpy.context.temp_override(active_object=target, selected_editable_objects=parts, selected_objects=parts,
                                           object=target):
                bpy.ops.object.join()
            target.data.transform(target.matrix_world)
            target.matrix_world = Matrix.Identity(4)
            target.name = name
            target.data.name = name
        lc = bpy.context.view_layer.layer_collection.children[coll.name]
        bpy.context.view_layer.active_layer_collection = lc
        path = os.path.join(folder, name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_active_collection=True, object_types={"EMPTY", "MESH"},
                                 use_mesh_modifiers=True, mesh_smooth_type="FACE", apply_unit_scale=True,
                                 apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                                 bake_space_transform=True, add_leaf_bones=False, path_mode="STRIP")
        print("FBX", name, len(made), "objects")

if MODE == "mug":
    shot("mug_check", (2.6, 1.0, -2.4), (2.3, 0.35, -1.22), 18, 800, 600, 64)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(OUT), "robtail_workshop.blend"))
for cam, fname in (() if MODE in ("artbook", "char_main", "mug", "fbx") else ((cam_game, "concept_game.png"), (cam_hero, "concept_hero.png"),
                                                 (cam_rear, "concept_rear.png"))):
    scene.camera = cam
    scene.render.filepath = os.path.join(OUT, fname)
    bpy.ops.render.render(write_still=True)
    print("RENDERED", fname)

if MODE == "fbx":
    export_fbx(os.path.join(os.path.dirname(OUT), "export", "fbx"))
