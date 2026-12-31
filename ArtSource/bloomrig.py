"""Shared toolkit: builds a humanoid rig, vertex-coloured meshes and solved poses, exports one FBX per character.
Character space everywhere in the scripts: x right, y up, z forward, metres and degrees."""
import bpy, math, json, os, sys
from mathutils import Vector, Matrix

FPS = 30
F, U, R = Vector((0, -1, 0)), Vector((0, 0, 1)), Vector((-1, 0, 0))
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS = os.path.join(ROOT, 'Assets/BloomGame/Art/Models')


def B(p): return Vector((-p[0], -p[2], p[1]))
def _rot(a, b, deg): return Matrix.Rotation(math.radians(deg), 3, a.cross(b))
def PYR(pitch, yaw, roll=0): return _rot(F, R, yaw) @ _rot(U, F, pitch) @ _rot(U, R, roll)
def aim(yaw, pitch):
    y, p = math.radians(yaw), math.radians(pitch)
    return B((math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p)))
def polar(yaw, radius, height):
    y = math.radians(yaw)
    return B((math.sin(y) * radius, height, math.cos(y) * radius))


# ---------------------------------------------------------------- skeleton
def skeleton(s=1.0, arm=1.0):
    """name -> (parent, head, tail) in character space."""
    b = {}
    def add(n, p, h, t): b[n] = (p, tuple(x * s for x in h), tuple(x * s for x in t))
    add('Root', None, (0, 0, 0), (0, 0, .2))
    add('Hips', 'Root', (0, .92, 0), (0, 1.02, 0))
    add('Spine', 'Hips', (0, 1.02, 0), (0, 1.17, 0))
    add('Chest', 'Spine', (0, 1.17, 0), (0, 1.40, 0))
    add('Neck', 'Chest', (0, 1.40, 0), (0, 1.47, 0))
    add('Head', 'Neck', (0, 1.47, 0), (0, 1.70, 0))
    for side, x in (('Left', -1), ('Right', 1)):
        a, f = .16 + .26 * arm, .16 + .50 * arm
        add(side + 'UpperArm', 'Chest', (x * .16, 1.35, 0), (x * a, 1.35, -.01))
        add(side + 'LowerArm', side + 'UpperArm', (x * a, 1.35, -.01), (x * f, 1.35, 0))
        add(side + 'Hand', side + 'LowerArm', (x * f, 1.35, 0), (x * (f + .10), 1.35, 0))
        add(side + 'UpperLeg', 'Hips', (x * .09, .88, 0), (x * .10, .48, .02))
        add(side + 'LowerLeg', side + 'UpperLeg', (x * .10, .48, .02), (x * .10, .09, 0))
        add(side + 'Foot', side + 'LowerLeg', (x * .10, .09, 0), (x * .10, .02, .14))
    add('Weapon', 'Root', (.9, .6, 0), (.9, 1.0, 0))
    return b


def build_armature(bones):
    arm = bpy.data.armatures.new('Rig')
    ob = bpy.data.objects.new('Rig', arm)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (p, h, t) in bones.items():
        e = arm.edit_bones.new(n)
        e.head, e.tail = B(h), B(t)
        e.align_roll(F if abs((B(t) - B(h)).normalized().dot(F)) < .9 else U)
        if p: e.parent = arm.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob


# ---------------------------------------------------------------- pose solver
DEFAULT = dict(
    hips=(0, -.05, 0), hr=(0, 0, 0), spine=(0, 0, 0), head=(0, 0, 0), spin=0.0, tilt=0.0, lift=0.0,
    lf=(-.13, 0, .10), rf=(.13, 0, -.08), lfr=(0, -8), rfr=(0, 14),
    bg=(60, .36, .95), ba=(150, -25), tw=0.0, held=1.0, bp=(0, .1, 0),
    lh=(-.30, .92, .12), rh=(.30, .92, .12), grip=.45, look=1.0)


def _mix(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * t


EASE = {'lin': lambda t: t, 'io': lambda t: t * t * (3 - 2 * t), 'in': lambda t: t * t * t, 'out': lambda t: 1 - (1 - t) ** 3}


def _frame(d, n):
    d = d.normalized(); n = (n - d * n.dot(d)).normalized()
    return Matrix((d, n, d.cross(n))).transposed()


def grounded(foot, ankle, s):
    """Lifts an ankle until neither heel nor toes of the turned foot reach below the ground."""
    return ankle + Vector((0, 0, max(0, -min((ankle + foot @ (B(q) * s)).z for q in ((0, -.09, -.04), (0, -.09, .21))))))


def _twobone(a, target, l1, l2, pole):
    v = target - a
    d = min(max(v.length, abs(l1 - l2) + .02), l1 + l2 - .004)
    dirn = v.normalized()
    bend = (pole - dirn * pole.dot(dirn)).normalized()
    c = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
    mid = a + dirn * (l1 * c) + bend * (l1 * math.sqrt(max(0, 1 - c * c)))
    return mid, a + dirn * d, bend


class Rig:
    def __init__(self, scale=1.0, arm=1.0):
        self.s = scale
        self.bones = skeleton(scale, arm)
        self.ob = build_armature(self.bones)
        self.rest = {b.name: b.matrix_local.copy() for b in self.ob.data.bones}
        self.h = {n: B(v[1]) for n, v in self.bones.items()}
        self.t = {n: B(v[2]) for n, v in self.bones.items()}

    def solve(self, p):
        s, h, t, out = self.s, self.h, self.t, {}
        root = PYR(p['tilt'], p['spin'])
        rp = B((0, p['lift'] * s, 0))
        def put(n, delta, pos):
            out[n] = Matrix.Translation(rp + root @ pos) @ (root @ delta @ self.rest[n].to_3x3()).to_4x4()
        put('Root', Matrix.Identity(3), Vector())
        hr = PYR(*p['hr']); hp = h['Hips'] + B(p['hips']) * s
        put('Hips', hr, hp)
        half = PYR(*(x * .5 for x in p['spine']))
        sr = hr @ half; sp = hp + hr @ (h['Spine'] - h['Hips']); put('Spine', sr, sp)
        cr = sr @ half; cp = sp + sr @ (h['Chest'] - h['Spine']); put('Chest', cr, cp)
        total = (p['hr'][1] + p['spine'][1] + 180) % 360 - 180
        rel = max(-65, min(65, -total)) * p['look']
        headr = PYR(p['head'][0], total + rel + p['head'][1], p['head'][2])
        np_ = cp + cr @ (h['Neck'] - h['Chest'])
        put('Neck', cr, np_)
        put('Head', headr, np_ + cr @ (h['Head'] - h['Neck']))

        ba = aim(*p['ba'])
        grip = B((0, 0, 0)) + polar(p['bg'][0], p['bg'][1] * s, p['bg'][2] * s) + B((p['hips'][0], 0, p['hips'][2])) * s
        rh = grip.lerp(B(p['rh']) * s, 1 - p['held'])
        lh = (B(p['lh']) * s).lerp(grip - ba * p['grip'] * s, p['tw'])
        wp = None
        for side, x, tgt in (('Right', 1, rh), ('Left', -1, lh)):
            ua, la, ha = side + 'UpperArm', side + 'LowerArm', side + 'Hand'
            a = cp + cr @ (h[ua] - h['Chest'])
            pole = cr @ B((x * .55, -.75, -.45))
            mid, end, bend = _twobone(a, tgt, (t[ua] - h[ua]).length, (t[la] - h[la]).length, pole)
            r0 = B((0, 0, -1))
            f0 = _frame(t[ua] - h[ua], r0); f1 = _frame(t[la] - h[la], r0)
            put(ua, _frame(mid - a, bend) @ f0.transposed(), a)
            dl = _frame(end - mid, bend) @ f1.transposed()
            put(la, dl, mid); put(ha, dl, end)
            if side == 'Right': wp = end
        wpos = (wp + (wp - out_mid(out, 'RightLowerArm', rp, root)).normalized() * .05 * s)
        bpos = (B(p['bp']) * s).lerp(wpos, p['held'])
        put('Weapon', _frame(ba, U if abs(ba.dot(U)) < .95 else F) @ _frame(U, F).transposed(), bpos)

        hy = PYR(0, p['hr'][1] * .6)
        for side, x, ft, fr in (('Left', -1, p['lf'], p['lfr']), ('Right', 1, p['rf'], p['rfr'])):
            ul, ll, fo = side + 'UpperLeg', side + 'LowerLeg', side + 'Foot'
            a = hp + hr @ (h[ul] - h['Hips'])
            yaw = PYR(0, fr[1]) @ hy
            foot = yaw @ PYR(fr[0], 0)
            ankle = grounded(foot, B((ft[0], ft[1], ft[2])) * s + B((0, .09 * s, 0)), s)
            pole = yaw @ B((x * .15, .1, 1))
            mid, end, bend = _twobone(a, ankle, (t[ul] - h[ul]).length, (t[ll] - h[ll]).length, pole)
            put(ul, _frame(mid - a, bend) @ _frame(t[ul] - h[ul], F).transposed(), a)
            put(ll, _frame(end - mid, bend) @ _frame(t[ll] - h[ll], F).transposed(), mid)
            put(fo, foot, end)
        return out

    def key(self, p, frame):
        world = p if isinstance(p.get('Root'), Matrix) else self.solve(p)      # a captured pose is already solved
        for n, (parent, _, _) in self.bones.items():
            pb = self.ob.pose.bones[n]
            pb.rotation_mode = 'QUATERNION'
            m = world[n]
            basis = (self.rest[parent].inverted() @ self.rest[n]).inverted() @ world[parent].inverted() @ m if parent \
                else self.rest[n].inverted() @ m
            loc, q, _ = basis.decompose()
            if n in self._last: q.make_compatible(self._last[n])
            self._last[n] = q.copy()
            pb.rotation_quaternion = q; pb.location = loc
            pb.keyframe_insert('rotation_quaternion', frame=frame)
            if n in ('Root', 'Hips', 'Weapon'): pb.keyframe_insert('location', frame=frame)

    def animate(self, clips):
        """Lays every clip on one timeline. Returns the clip table used by Unity to slice it."""
        self._last, table, cursor = {}, [], 0
        for c in clips:
            n = c['len']
            for f in range(n + 1):
                self.key(c['fn'](f / n) if 'fn' in c else sample(c['keys'], f), cursor + f)
            table.append(dict(name=c['name'], start=cursor, end=cursor + n, loop=c.get('loop', False), marks=c.get('marks', [])))
            cursor += n + 5
        bpy.context.scene.frame_start, bpy.context.scene.frame_end = 0, cursor
        bpy.context.scene.render.fps = FPS
        return table


def out_mid(out, bone, rp, root):
    return root.transposed() @ (out[bone].translation - rp)


def sample(keys, f):
    """keys: [(frame, params, ease)], params carry over from the previous key."""
    full, cur = [], dict(DEFAULT)
    for k in keys:
        cur = {**cur, **k[1]}
        full.append((k[0], cur, k[2] if len(k) > 2 else 'io'))
    if f <= full[0][0]: return full[0][1]
    for (t0, a, _), (t1, b, e) in zip(full, full[1:]):
        if f <= t1:
            u = EASE[e]((f - t0) / (t1 - t0))
            return {k: _mix(a[k], b[k], u) for k in a}
    return full[-1][1]


# ---------------------------------------------------------------- meshes
def srgb(hexs, a=1.0):
    return tuple(int(hexs[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (a,)


class Mesh:
    """Vertex-coloured mesh. Alpha stores outline width (0 none, 1 full)."""
    def __init__(self, scale=1.0): self.v, self.f, self.c, self.w, self.s = [], [], [], [], scale
    solid = False
    def vert(self, p, col, w):
        self.v.append(B(p) * self.s); self.c.append(col); self.w.append({w: 1.0} if isinstance(w, str) else w)
        return len(self.v) - 1

    def tube(self, rings, col, w=None, sides=8, cap=(True, True), flat=False):
        """rings: [(centre, rx, rz, weight, colour?)], cross-sections perpendicular to the path."""
        pts = [Vector(r[0]) for r in rings]; loops = []
        for i, r in enumerate(rings):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])
            d = d.normalized() if d.length > 1e-6 else Vector((0, 1, 0))
            ref = Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((0, 1, 0))
            ax = ref.cross(d).normalized(); az = d.cross(ax).normalized()
            loop = []
            for k in range(sides):
                a = 2 * math.pi * k / sides
                loop.append(self.vert(pts[i] + ax * math.cos(a) * r[1] + az * math.sin(a) * r[2],
                                      r[4] if len(r) > 4 else col, r[3] if len(r) > 3 and r[3] else w))
            loops.append(loop)
        for a, b in zip(loops, loops[1:]):
            for k in range(sides):
                self.f.append((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        if cap[0]: self.f.append(tuple(reversed(loops[0])))
        if cap[1]: self.f.append(tuple(loops[-1]))
        return self

    def ball(self, c, r, col, w, sides=8, rings=5, lo=-90, hi=90, rot=None):
        """Ellipsoid, optionally only the band between two latitudes."""
        r = (r, r, r) if not isinstance(r, tuple) else r; m = rot or Matrix.Identity(3); loops = []
        for i in range(rings + 1):
            la = math.radians(lo + (hi - lo) * i / rings)
            loops.append([self.vert(Vector(c) + m @ Vector((math.cos(la) * math.cos(2 * math.pi * k / sides) * r[0],
                          math.sin(la) * r[1], math.cos(la) * math.sin(2 * math.pi * k / sides) * r[2])), col, w) for k in range(sides)])
        for a, b in zip(loops, loops[1:]):
            for k in range(sides): self.f.append((a[k], b[k], b[(k + 1) % sides], a[(k + 1) % sides]))
        return self

    def box(self, c, size, col, w, rot=(0, 0, 0), taper=1.0):
        from mathutils import Euler
        m = Euler([math.radians(a) for a in rot]).to_matrix(); i = len(self.v)
        for y in (-1, 1):
            k = taper if y > 0 else 1
            for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                self.vert(Vector(c) + m @ Vector((x * size[0] * k / 2, y * size[1] / 2, z * size[2] * k / 2)), col, w)
        for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): self.f.append(tuple(i + j for j in q))
        return self

    def sheet(self, rows, col, w, thick=.012):
        """Thin cloth panel from rows of points, closed on both sides."""
        n = len(rows[0]); ids = []
        for off in (thick / 2, -thick / 2):
            ids.append([[self.vert(Vector(p) + Vector((0, 0, off)), col, w[i] if isinstance(w, list) else w) for p in row] for i, row in enumerate(rows)])
        for s, g in enumerate(ids):
            for a, b in zip(g, g[1:]):
                for k in range(n - 1):
                    q = (a[k], a[k + 1], b[k + 1], b[k]); self.f.append(q if s else tuple(reversed(q)))
        a, b = ids
        for i in range(len(rows) - 1):
            self.f.append((a[i][0], a[i + 1][0], b[i + 1][0], b[i][0])); self.f.append((b[i][-1], b[i + 1][-1], a[i + 1][-1], a[i][-1]))
        for k in range(n - 1):
            self.f.append((b[0][k], b[0][k + 1], a[0][k + 1], a[0][k])); self.f.append((a[-1][k], a[-1][k + 1], b[-1][k + 1], b[-1][k]))
        return self

    def build(self, name, rig=None):
        me = bpy.data.meshes.new(name)
        me.from_pydata(self.v, [], self.f); me.validate()
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if self.solid:      # lumps that are not quite closed: each must face away from its own middle
            left = set(bm.faces)
            while left:
                part, todo = [], [left.pop()]
                while todo: f = todo.pop(); part.append(f); more = {g for e in f.edges for g in e.link_faces if g in left}; left -= more; todo += more
                mid = sum((f.calc_center_median() for f in part), Vector()) / len(part)
                if sum(f.normal.dot(f.calc_center_median() - mid) * f.calc_area() for f in part) < 0: bmesh.ops.reverse_faces(bm, faces=part)
        bm.to_mesh(me); bm.free()
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for loop in me.loops: ca.data[loop.index].color_srgb = self.c[loop.vertex_index]
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        mat = bpy.data.materials.get('Ink') or bpy.data.materials.new('Ink'); me.materials.append(mat)
        if rig:
            for i, w in enumerate(self.w):
                for b, x in w.items(): (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([i], x, 'REPLACE')
            ob.parent = rig.ob; m = ob.modifiers.new('Rig', 'ARMATURE'); m.object = rig.ob
        return ob


# ---------------------------------------------------------------- scene, export, preview
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export(name, objs, clips=None):
    os.makedirs(MODELS, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    roots = [o for o in objs if o.parent is None]
    for o in roots: o.rotation_mode = 'XYZ'; o.rotation_euler.z += math.pi      # Unity's axis baking turns models round; imported glTF objects ignore euler angles until told otherwise
    bpy.ops.export_scene.fbx(filepath=f'{MODELS}/{name}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB',
        add_leaf_bones=False, bake_anim=clips is not None, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.0)
    for o in roots: o.rotation_euler.z -= math.pi
    if clips is not None:
        with open(f'{MODELS}/{name}.clips.json', 'w') as f: json.dump(dict(fps=FPS, clips=clips), f, indent=1)
    print('EXPORTED', name, sum(len(o.data.polygons) for o in objs if o.type == 'MESH'), 'faces')


def preview(path, shots, target=(0, .95, 0), dist=4.2, yaw=205, pitch=12, size=260, cols=8, colour='VERTEX'):
    """shots: list of frames (or None for the current one). Writes one contact sheet."""
    import subprocess, tempfile, glob
    sc = bpy.context.scene
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam
    d = -aim(yaw, -pitch); cam.location = B(target) + d * dist
    cam.rotation_euler = (B(target) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 50
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading
    sh.light = 'STUDIO'; sh.color_type = colour; sh.show_object_outline = True; sh.show_cavity = True
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.world = sc.world or bpy.data.worlds.new('W'); sc.world.color = (.75, .68, .55)
    sc.view_settings.view_transform = 'Standard'
    tmp = tempfile.mkdtemp()
    for i, f in enumerate(shots):
        if f is not None: sc.frame_set(f)
        sc.render.filepath = f'{tmp}/{i:03d}.png'; bpy.ops.render.render(write_still=True)
    rows = math.ceil(len(shots) / cols)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f'{tmp}/%03d.png', '-vf', f'tile={min(cols, len(shots))}x{rows}', '-frames:v', '1', path])
    print('PREVIEW', path)
