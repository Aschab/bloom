"""The small enemies of the chapters: Blot, Drummer, Kappa, Toad, ShadowWolf and Chochin, the haunted paper lantern (Lantern.fbx is the stone one by the road).
Bodies are sculpted from distance fields, then reduced; brush strokes, plates and paper are laid on top. Every vertex follows exactly one bone.
Usage: minions.py -- --kind Blot [--preview folder]"""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
from bloomrig import _frame, _twobone
import numpy as np, bmesh, openvdb, tripo
from mathutils import Quaternion
from mathutils.bvhtree import BVHTree


def V(*p): return Vector(p)
def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))
def rgb(h): return np.array(srgb(h)[:3])
def ease(a, b, x): return tripo.smooth(a, b, x)
def wave(t, phase=0.0): return math.sin(2 * math.pi * (t + phase))


# ---------------------------------------------------------------- sculpting with distance fields, character space
def egg(c, r, turn=(0, 0, 0)):
    m = np.array(turned(*turn)); c, r = np.array(c, float), np.array((r,) * 3 if isinstance(r, (int, float)) else r, float)
    def f(p): q = (p - c) @ m; a = np.linalg.norm(q / r, axis=1); return a * (a - 1) / np.maximum(np.linalg.norm(q / r / r, axis=1), 1e-6)
    return f


def turned(pitch, yaw=0, roll=0):
    """Rotation in character space, same signs as PYR: lean forward, turn right, tip right."""
    x, y, z = (math.radians(a) for a in (pitch, yaw, roll)); return Matrix.Rotation(y, 3, 'Y') @ Matrix.Rotation(x, 3, 'X') @ Matrix.Rotation(-z, 3, 'Z')


def limb(*pts):
    """A chain of tapered capsules. pts: (x, y, z, radius)."""
    pts = [np.array(p, float) for p in pts]
    def f(p):
        d = np.full(len(p), 1e9)
        for a, b in zip(pts, pts[1:]): v = b[:3] - a[:3]; u = np.clip((p - a[:3]) @ v / max(v @ v, 1e-9), 0, 1); d = np.minimum(d, np.linalg.norm(p - a[:3] - u[:, None] * v, axis=1) - a[3] - u * (b[3] - a[3]))
        return d
    return f


def merge(k, *fs):
    """Shapes flowing into each other, k: how wide the seam is."""
    def f(p):
        d = fs[0](p)
        for g in fs[1:]: e = g(p); h = np.clip(.5 + .5 * (e - d) / k, 0, 1); d = e + (d - e) * h - k * h * (1 - h)
        return d
    return f


def grain(p, f=1.0, seed=0.0):
    """Smooth noise 0..1. f: how fine, one number or one per axis."""
    q = p * f + seed * 17.3; i = np.floor(q); u = q - i; u = u * u * (3 - 2 * u); out = 0
    for c in np.ndindex(2, 2, 2): c = np.array(c); h = np.sin((i + c) @ np.array((127.1, 311.7, 74.7)) + seed) * 43758.5453; out = out + (h - np.floor(h)) * np.prod(np.where(c, u, 1 - u), 1)
    return out


def lay(c, m, col): return c + (np.asarray(col) - c) * np.clip(m, 0, 1)[:, None]


def sculpt(rig, field, lo, hi, step, faces, who, paint, line=.8, keep=None, soft=1):
    """Turns a field into a reduced, painted mesh. who(p) -> bone names, paint(p, n) -> colours, keep(p) -> 0..1 where detail must survive."""
    ax = [np.arange(a, b + step, step) for a, b in zip(lo, hi)]; shape = tuple(len(a) for a in ax); p = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
    d = np.concatenate([field(q) for q in np.array_split(p, max(1, len(p) // 400000))]).reshape(shape); g = openvdb.FloatGrid(1.0); g.copyFromArray(np.clip(d, -4 * step, 4 * step).astype('f4')); v, tri, quad = g.convertToPolygons(0.0)
    me = bpy.data.meshes.new('Sculpt'); me.from_pydata(v.tolist(), [], tri.tolist() + quad.tolist()); ob = bpy.data.objects.new('Sculpt', me); bpy.context.scene.collection.objects.link(ob); tripo.put(me, v * step + np.array(lo))
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    tripo.reduce(ob, faces, keep and keep(tripo.points(me))); p = tripo.points(me); names = who(p); tripo.ink(ob, paint(p, facing(me)), line if not callable(line) else line(p)); tripo.calm(ob, soft); tripo.bind(ob, rig, {b: (names == b) * 1.0 for b in np.unique(names)}); return ob


def facing(me): a = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('normal', a); a = a.reshape(-1, 3); return np.stack((-a[:, 0], a[:, 2], -a[:, 1]), 1)


def nearest(p, bones, segs):
    """The bone whose segment is closest. segs: bone -> (from, to, reach); a larger reach claims more."""
    d = []
    for b in bones: a, e, r = np.array(segs[b][0], float), np.array(segs[b][1], float), segs[b][2]; v = e - a; u = np.clip((p - a) @ v / (v @ v), 0, 1); d.append(np.linalg.norm(p - a - u[:, None] * v, axis=1) / r)
    return np.array(bones)[np.argmin(np.stack(d), 0)]


class Skin:
    """The surface of a sculpted part, so that eyes, ropes and strokes can sit on it."""
    def __init__(self, ob): self.t = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    def at(self, p):
        q, n, _, _ = self.t.find_nearest(B(p)); return V(-q.x, q.z, -q.y), V(-n.x, n.z, -n.y)
    def hit(self, p, look, far=3.0):
        """Looking from outside against `look` towards p."""
        look = V(*look).normalized(); q, n, _, _ = self.t.ray_cast(B(V(*p) + look * far), B(-look), far * 2); return (V(-q.x, q.z, -q.y), V(-n.x, n.z, -n.y)) if q else self.at(p)


def curve(p, n):
    """Smooth path through a few points."""
    p = [V(*q) for q in p]; out = []
    for i in range(n + 1):
        f = i / n * (len(p) - 1); k = min(int(f), len(p) - 2); t = f - k; a, b, c, d = p[max(0, k - 1)], p[k], p[k + 1], p[min(len(p) - 1, k + 2)]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out


class Kit(Mesh):
    """Hand-laid pieces. bone is what the next pieces follow."""
    bone = 'Root'
    def loop(self, c, a, b, ra, rb, n, col, turn=0.0): return [self.vert(c + a * math.cos(t) * ra + b * math.sin(t) * rb, col, self.bone) for t in (2 * math.pi * (k + turn) / n for k in range(n))]
    def join(self, a, b):
        for k in range(len(a)): self.f.append((a[k], a[(k + 1) % len(a)], b[(k + 1) % len(a)], b[k]))
    def fan(self, a, p, col):
        t = self.vert(p, col, self.bone)
        for k in range(len(a)): self.f.append((a[k], a[(k + 1) % len(a)], t))

    def dome(self, at, look, r, high, cols, sides=8, up=(0, 1, 0), sink=.25):
        """A round cap: eyes, pupils, studs, warts. cols: one colour per ring from the rim to the crown."""
        at, look = V(*at), V(*look).normalized(); a = V(*up).cross(look).normalized(); b = look.cross(a); r = r if isinstance(r, tuple) else (r, r); n = len(cols) - 1; last = self.loop(at - look * high * sink, a, b, *r, sides, cols[0]); base = last
        for i in range(1, n): t = math.pi / 2 * i / n; new = self.loop(at + look * high * math.sin(t), a, b, r[0] * math.cos(t), r[1] * math.cos(t), sides, cols[i]); self.join(last, new); last = new
        self.fan(last, at + look * high, cols[-1]); self.f.append(tuple(base)); return self

    def tuft(self, at, d, length, width, thick, c0, c1, curl=(0, 0, 0), n=(0, 1, 0), mid=.8, root=1.0):
        """One brush stroke of fur, as on the great wolf: a flat blade that swells, bends by curl and ends in a point. n is the way its flat side looks."""
        at, d, curl, n = V(*at), V(*d).normalized(), V(*curl), V(*n); s = d.cross(n); s = (s if s.length > .05 else d.cross(V(.3, 1, .2))).normalized(); n = s.cross(d).normalized(); w = width * mid; c = at + d * length * .5 + curl * .3
        a = [self.vert(at + p * root, c0, self.bone) for p in (s * width / 2, n * thick / 2, -s * width / 2, -n * thick / 2)]; b = [self.vert(c + p, mix(c0, c1, .55), self.bone) for p in (s * w / 2, n * thick * .45, -s * w / 2, -n * thick * .45)]; self.join(a, b); self.fan(b, at + d * length + curl, c1)

    def web(self, at, d, side, length, width, thick, skin, membrane, tip, fingers=4):
        """A webbed hand or foot: fingers spread like a fan, skin between them."""
        at, d = V(*at), V(*d).normalized(); side = V(*side); side = (side - d * side.dot(d)).normalized(); up = side.cross(d); edge = []
        for i in range(fingers * 2 - 1):
            t = i / (fingers * 2 - 2) * 2 - 1; far = (1 - .22 * t * t) if i % 2 == 0 else .62; edge.append((at + d * length * far + side * width / 2 * t * (.55 + .45 * far), tip if i % 2 == 0 else membrane))
        rim = [(at - side * width * .20, skin)] + edge + [(at + side * width * .20, skin)]; a, b = ([self.vert(q + up * k * thick * (.5 if c == skin else .22), c, self.bone) for q, c in rim] for k in (1, -1)); mid = [self.vert(at + d * length * .25 + up * k * thick * .55, skin, self.bone) for k in (1, -1)]; n = len(rim)
        for i in range(n): j = (i + 1) % n; self.f += [(a[i], a[j], mid[0]), (b[j], b[i], mid[1]), (a[j], a[i], b[i], b[j])]

    def strand(self, pts, r0, r1, c0, c1, sides=5, flat=1.0, swell=0.0, bones=None, cap=(True, True)):
        """A soft rope from r0 to r1 thick. bones: one per point if it bends."""
        n = len(pts) - 1; r = [r0 + (r1 - r0) * i / n + swell * math.sin(math.pi * i / n) for i in range(n + 1)]
        self.tube([(p, r[i], r[i] * flat, bones[i] if bones else self.bone, mix(c0, c1, i / n)) for i, p in enumerate(pts)], c0, self.bone, sides, cap)

    def band(self, pts, side, widths, thick, c0, c1, bones=None):
        """Cloth, paper or rope with square edges. side: the way its width runs."""
        n = len(pts) - 1; last = None; side = V(*side).normalized()
        for i, p in enumerate(pts):
            p = V(*p); d = (V(*pts[min(i + 1, n)]) - V(*pts[max(i - 1, 0)])).normalized(); s = (side - d * side.dot(d)).normalized(); o = s.cross(d); w = (widths[i] if isinstance(widths, (list, tuple)) else widths) / 2; new = [self.vert(p + s * a * w + o * b * thick / 2, mix(c0, c1, i / n), bones[i] if bones else self.bone) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))]
            if last: self.join(last, new)
            else: self.f.append(tuple(new))
            last = new
        self.f.append(tuple(last))

    def stroke(self, skin, pts, width, col, tip=None, n=6, thick=.010, taper=(.25, .0), bone=None, look=None):
        """Paint laid on a surface: a thin ribbon that hugs the skin and runs dry at its end. look: throw it on from that side instead of moving to the nearest point."""
        path = [skin.hit(p, look(p) if callable(look) else look) if look else skin.at(p) for p in curve(pts, n)]; last = None; tip = tip or col
        for i, (p, nn) in enumerate(path):
            d = (path[min(i + 1, n)][0] - path[max(i - 1, 0)][0]).normalized(); s = d.cross(nn).normalized(); u = i / n; w = width / 2 * max(.04, min(1, taper[0] + u * 4) * min(1, taper[1] + (1 - u) * 2.2)); c = mix(col, tip, u); b = bone(p) if callable(bone) else bone or self.bone
            new = [self.vert(p + q, c, b) for q in (s * w - nn * thick, nn * thick, -s * w - nn * thick)]
            if last: self.join(last, new)
            else: self.f.append(tuple(new))
            last = new
        self.f.append(tuple(last))


def finish(name, parts, floor=.60, reach=.30, seed=0):
    """Joins the parts and lets darkness gather in the creases, as a brush would."""
    ob = tripo.join(name, parts); me = ob.data; tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get()); r = random.Random(seed + 3); rays = []
    while len(rays) < 28:
        d = V(r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1)).normalized(); rays.append(d)
    dark = np.empty(len(me.vertices))
    for v in me.vertices:
        o = v.co + v.normal * .012; hit = [tree.ray_cast(o, (d if d.dot(v.normal) > 0 else -d), reach)[3] for d in rays]; dark[v.index] = sum(1 - h / reach for h in hit if h is not None) / len(rays)
    a = me.color_attributes['Col']; c = np.empty(len(me.loops) * 4, 'f4'); a.data.foreach_get('color_srgb', c); c = c.reshape(-1, 4); vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi)
    k = 1 - (1 - floor) * np.clip(dark * 1.7, 0, 1)[vi]; c[:, :3] *= np.where(c[:, 3] > .02, k, 1)[:, None]; a.data.foreach_set('color_srgb', c.ravel()); return ob


# ---------------------------------------------------------------- a skeleton for creatures
class Beast:
    """Bones as in bloomrig: name -> (parent, head, tail). A pose is a dict in character space:
    bone: (pitch, yaw, roll) against its parent; bone@: shift; bone*: size (across, along, through the bone), which must be even above a limb that stands;
    limb: (x, y, z, pitch, hold): where its sole is, away from rest, how far the foot tips, and whether it obeys (1) or hangs loose (0)."""
    def __init__(self, bones, limbs={}):
        self.bones, self.limbs, self.ob = bones, limbs, build_armature(bones); self.rest = {b.name: b.matrix_local.copy() for b in self.ob.data.bones}; self.h = {n: B(v[1]) for n, v in bones.items()}; self.plan = {}
        for n, (u, l, f, sole) in limbs.items():
            a, k, e = self.h[u], self.h[l], self.h[f]; d = (e - a).normalized(); pole = (k - a) - d * (k - a).dot(d); self.plan[n] = (u, l, f, B(sole), pole.normalized())

    def solve(self, p):
        out = {}
        for n, (parent, _, _) in self.bones.items():
            h, r = self.h[n], self.rest[n].to_3x3(); m = Matrix.Translation(h + B(p.get(n + '@', (0, 0, 0)))) @ PYR(*p.get(n, (0, 0, 0))).to_4x4()
            if n + '*' in p: m = m @ (r @ Matrix.Diagonal(p[n + '*']) @ r.inverted()).to_4x4()
            m = m @ Matrix.Translation(-h); out[n] = out[parent] @ m if parent else m
        for n, (u, l, f, sole, pole) in self.plan.items():
            if n not in p: continue
            h, (x, y, z, pitch, hold) = self.h, p[n]; size = out[u].to_scale().x; root = out['Root']; a = out[self.bones[u][0]] @ h[u]; turn = root.to_3x3(); foot = turn @ PYR(pitch, 0); ankle = root @ (sole + B((x, y, z))) - foot @ (sole - h[f]) * size
            mid, end, bend = _twobone(a, ankle, (h[l] - h[u]).length * size, (h[f] - h[l]).length * size, turn @ pole); goal = [_frame(mid - a, bend) @ _frame(h[l] - h[u], pole).transposed(), _frame(end - mid, bend) @ _frame(h[f] - h[l], pole).transposed(), foot]
            for b, g, nxt in zip((u, l, f), goal, (l, f, None)):
                q = out[b].to_quaternion().slerp(g.to_quaternion(), hold); out[b] = Matrix.Translation(a) @ q.to_matrix().to_4x4() @ Matrix.Scale(size, 4) @ Matrix.Translation(-h[b]); a = out[b] @ h[nxt] if nxt else a
        return out

    def key(self, p, frame):
        world = self.solve(p)
        for n, (parent, _, _) in self.bones.items():
            m = world[n] @ self.rest[n]; b = (self.rest[parent].inverted() @ self.rest[n]).inverted() @ (world[parent] @ self.rest[parent]).inverted() @ m if parent else self.rest[n].inverted() @ m
            loc, q, size = b.decompose(); pb = self.ob.pose.bones[n]; pb.rotation_mode = 'QUATERNION'
            if n in self.last: q.make_compatible(self.last[n])
            self.last[n] = q.copy(); pb.location, pb.rotation_quaternion, pb.scale = loc, q, size
            for c in ('location', 'rotation_quaternion', 'scale'): pb.keyframe_insert(c, frame=frame)

    def animate(self, clips):
        self.last, table, at = {}, [], 0
        for c in clips:
            for f in range(c['len'] + 1): self.key(c['fn'](f / c['len']) if 'fn' in c else tween(c['keys'], f), at + f)
            table.append(dict(name=c['name'], start=at, end=at + c['len'], loop='fn' in c, marks=c.get('marks', []))); at += c['len'] + 5
        s = bpy.context.scene; s.frame_start, s.frame_end, s.render.fps = 0, at, FPS; return table


def blend(a, b, u):
    def none(k): return (1, 1, 1) if k[-1] == '*' else (0, 0, 0, 0, 1) if len(a.get(k) or b[k]) == 5 else (0, 0, 0)
    return {k: tuple(x + (y - x) * u for x, y in zip(a.get(k) or none(k), b.get(k) or none(k))) for k in {**a, **b}}


def tween(keys, f):
    """keys: [(frame, pose, ease)]. What a pose does not name goes on as before."""
    full, cur = [], {}
    for k in keys: cur = {**cur, **k[1]}; full.append((k[0], cur, k[2] if len(k) > 2 else 'io'))
    for (t0, a, _), (t1, b, e) in zip(full, full[1:]):
        if f <= t1: return blend(a, b, EASE[e](max(0, f - t0) / (t1 - t0)))
    return full[-1][1]


def loop(name, n, fn): return dict(name=name, len=n, fn=fn, loop=True)
def act(name, *keys, marks=()): return dict(name=name, len=keys[-1][0], keys=list(keys), marks=list(marks))


# ---------------------------------------------------------------- Blot
def blot():
    rig = Beast(dict(Root=(None, (0, 0, 0), (0, 0, .2)), Body=('Root', (0, .06, 0), (0, .36, 0)), Tip=('Body', (.005, .43, 0), (.06, .60, -.03)), LeftFoot=('Root', (-.10, .035, .05), (-.10, .035, .15)), RightFoot=('Root', (.10, .035, .05), (.10, .035, .15))))
    drops = [limb((c * .13, .17, s_ * .13, .09), (c * (.205 + .015 * (k % 2)), (.085, .045, .10)[k % 3], s_ * (.200 + .015 * (k % 2)), .050)) for k in range(7) for c, s_ in [(math.sin(k * .898 + .45), math.cos(k * .898 + .45))]]
    field = merge(.045, egg((0, .245, 0), (.235, .185, .228)), limb((0, .32, 0, .150), (0, .43, -.01, .070), (.018, .505, -.02, .046), (.062, .562, -.035, .034), (.112, .570, -.045, .026), (.138, .535, -.05, .015)), *drops)
    def paint(p, n):
        c = np.tile(rgb('1d1a26'), (len(p), 1)); c = lay(c, ease(.1, .9, n[:, 1] * .7 - n[:, 0] * .6) * .9, rgb('4d4664')); c = lay(c, ease(.45, 1, -n[:, 2] * .6 + n[:, 0] * .55 - n[:, 1] * .2) * .6, rgb('554b6c')); return lay(c, ease(.16, .05, p[:, 1]) * .8, rgb('100e15'))
    body = sculpt(rig, field, (-.34, -.04, -.34), (.34, .66, .34), .012, 410, lambda p: np.where(p[:, 1] > .425, 'Tip', 'Body'), paint, .9, lambda p: .6 * (p[:, 1] > .42) + .3 * (p[:, 1] < .12), 2); skin = Skin(body); m = Kit(); m.bone = 'Body'
    white, ink, pale = srgb('fbf7ec', 0), srgb('0d0b11', 0), srgb('dcd6ea', 0)
    for x, r, dy in ((-1, .088, 0), (1, .080, .010)):
        q, n = skin.hit((x * .086, .285 + dy, 0), (x * .15, .10, 1)); n = (n + V(0, 0, 1.2)).normalized(); m.dome(q, n, r + .011, .026, [ink, ink, ink], 10); m.dome(q + n * .004, n, r, .040, [white] * 4, 10); q = q + n * .040 + V(-x * .024, -.004, 0); m.dome(q, n, (.040, .050), .012, [ink] * 3, 8, sink=1.2); m.dome(q + n * .009 + V(-.016, .018, 0), n, .015, .007, [white] * 2, 5)
        lid = srgb('1f1b2a', .5); m.dome(q - n * .034 + V(x * .024, r * .93, 0), n, (r * 1.10, r * .46), .046, [lid] * 3, 9, (-x * .50, 1, 0))      # up to no good
    m.stroke(skin, [(-.066, .180, 0), (-.030, .152, 0), (.022, .148, 0), (.070, .172, 0), (.096, .206, 0)], .024, white, n=8, thick=.007, taper=(.35, .2), look=(0, 0, 1))      # a smirk
    m.stroke(skin, [(-.105, .385, 0), (-.080, .415, 0), (-.052, .445, 0)], .050, pale, srgb('b9b2cc', 0), n=4, thick=.006, taper=(.35, .2), look=(-.25, .35, 1)); m.stroke(skin, [(-.200, .150, 0), (-.212, .215, 0), (-.205, .270, 0)], .036, pale, srgb('8d86a8', 0), n=4, thick=.006, taper=(.3, .1), look=(-.75, .1, .7))      # wet light
    for f, x in (('Left', -1), ('Right', 1)): m.bone = f + 'Foot'; m.dome((x * .10, .0, .055), (0, 1, 0), (.064, .090), .10, [srgb('15121a', .8), srgb('231f2c', .8), srgb('3b3548', .8)], 8, (0, 0, -1), 0)
    return rig, finish('Blot', [body, m.build('Bits', rig)], .75), blot_clips()


def blot_clips():
    def squash(k): return (1 + (1 - k) * .62, k, 1 + (1 - k) * .62)
    def feet(y, pitch=0.0, z=0.0): return {s + 'Foot@': (0, y, z) for s in ('Left', 'Right')} | {s + 'Foot': (pitch, 0, 0) for s in ('Left', 'Right')}
    def idle(t): return {'Body*': squash(1 + .035 * wave(t)), 'Body': (0, 0, 3 * wave(t, .1)), 'Tip': (5 * wave(t, -.2), 0, 10 * wave(t, -.12))}
    def hop(t):
        air = max(0, math.sin(math.pi * (t - .22) / .62)) if .22 < t < .84 else 0; k = float(np.interp(t, [0, .10, .24, .36, .55, .76, .86, .93, 1], [.74, .70, 1.22, 1.14, 1.0, 1.12, .96, .72, .74])); lag = float(np.interp(t, [0, .12, .26, .45, .62, .80, .92, 1], [30, 18, -34, -26, 6, 30, 48, 30]))
        return {'Body@': (0, .26 * air, 0), 'Body*': squash(k), 'Body': (float(np.interp(t, [0, .14, .3, .55, .8, 1], [8, 16, 14, 0, -12, 8])), 0, 0), 'Tip': (lag, 0, lag * .35), **feet(.27 * max(0, air - .06), 30 * air * (.6 - t) * 2, .02 * air)}
    def air(t): return {'Body@': (0, .30, 0), 'Body*': squash(1.05 + .16 * wave(2 * t)), 'Body': (24 * wave(t), 30 * wave(t, .25), 26 * wave(t, .3)), 'Tip': (46 * wave(2 * t, .2), 0, 40 * wave(2 * t)), 'LeftFoot@': (-.03, .27 + .05 * wave(2 * t), .02), 'RightFoot@': (.03, .27 - .05 * wave(2 * t), .02), 'LeftFoot': (50 * wave(2 * t), 0, 0), 'RightFoot': (-50 * wave(2 * t), 0, 0)}
    flat = {'Body': (-78, 0, 12), 'Body@': (0, .16, -.06), 'Body*': (1.12, .95, .86), 'Tip': (-20, 0, 60), 'LeftFoot@': (-.02, .17, -.07), 'RightFoot@': (.02, .13, -.05), 'LeftFoot': (-80, -18, 0), 'RightFoot': (-66, 24, 0)}
    return [loop('Idle', 36, idle), loop('March', 18, hop),
        act('Attack', (0, idle(0)), (5, {'Body*': squash(1.08), 'Body': (-10, 0, 0), 'Tip': (24, 0, 0)}), (15, {'Body*': squash(.46), 'Body': (6, 0, 0), 'Body@': (0, 0, -.06), 'Tip': (50, 0, 20), **feet(0, 0, -.02)}), (17, {'Body*': squash(1.34), 'Body': (34, 0, 0), 'Body@': (0, .20, .16), 'Tip': (-60, 0, 0), **feet(.10, 60, .04)}, 'out'),
            (20, {'Body*': squash(1.10), 'Body': (74, 0, 0), 'Body@': (0, .20, .40), 'Tip': (-30, 0, 0), **feet(.17, 70, .22)}, 'lin'), (22, {'Body*': squash(.80), 'Body': (58, 0, 0), 'Body@': (0, .22, .34), 'Tip': (60, 0, 20)}, 'out'), (28, {'Body*': squash(.66), 'Body': (6, 0, 0), 'Body@': (0, 0, .20), 'Tip': (40, 0, 30), **feet(0, 0, .18)}, 'in'), (33, {'Body*': squash(1.12), 'Body@': (0, .07, .08), 'Tip': (-20, 0, 0), **feet(.06, 0, .08)}), (40, {**idle(0), 'Body@': (0, 0, 0), **feet(0)}), marks=(15, 20, 40)),
        act('Stagger', (0, idle(0)), (3, {'Body*': squash(.72), 'Body': (-34, 0, 14), 'Body@': (0, .08, -.10), 'Tip': (64, 0, -30), 'LeftFoot': (-34, 0, 0), 'LeftFoot@': (0, .06, .02)}, 'out'), (9, {'Body*': squash(1.12), 'Body': (10, 0, -10), 'Tip': (-40, 0, 24), 'LeftFoot': (0, 0, 0), 'LeftFoot@': (0, 0, 0)}), (18, {**idle(0), 'Body@': (0, 0, 0)})),
        loop('Air', 16, air), act('Down', (0, flat), (2, {})),
        act('GetUp', (0, flat), (6, {'Body': (-60, 0, 0), 'Body*': squash(.80), 'Body@': (0, .17, -.04), 'LeftFoot': (-100, 0, 0), 'RightFoot': (-30, 0, 0)}), (12, {'Body*': squash(1.25), 'Body': (12, 0, 0), 'Body@': (0, .12, 0), 'Tip': (-40, 0, 0), **feet(.12)}), (16, {'Body*': squash(.70), 'Body': (0, 0, 0), 'Body@': (0, 0, 0), 'Tip': (40, 0, 20), **feet(0)}), (20, idle(0)))]


# ---------------------------------------------------------------- Drummer
DRUM = dict(at=V(0, .88, .555), n=V(0, .74, .67).normalized(), r=.375, half=.235)


def drummer():
    """The spearman without his spear: a war drum hangs from his neck and a small banner shows where the beat comes from."""
    import army
    rig = Rig(1.0, 1.0); man, spear = army.ashigaru(rig); bpy.data.objects.remove(spear); m = Kit(); m.bone = 'Chest'; c, n, R, H = DRUM['at'], DRUM['n'], DRUM['r'], DRUM['half']; w = V(1, 0, 0); u = n.cross(w); u = u if u.y > 0 else -u; r = random.Random(2)
    lacquer, light, hoop, brass, cream, grime, ink = srgb('45272a', .8), srgb('6d423c', .8), srgb('231c22', .8), srgb('b8935a', .5), srgb('f3e8cc', .6), srgb('cdb990', .6), srgb('1c181e', 0)
    def ring(h, q, col): return m.loop(c + n * h, w, u, q, q, 18, col)
    rows = [ring(h * H, R * q, col) for h, q, col in ((-1, .84, hoop), (-.80, .905, hoop), (-.78, .89, lacquer), (-.40, .975, light), (0, 1.0, lacquer), (.40, .975, light), (.78, .89, lacquer), (.80, .905, hoop), (1.0, .865, hoop), (1.03, .82, grime), (1.02, .70, cream), (1.02, .30, cream))]
    for a, b in zip(rows, rows[1:]): m.join(a, b)
    m.f += [tuple(reversed(rows[0])), tuple(rows[-1])]
    for k in range(18):      # streaks of old lacquer
        for row, j in ((3, .5), (5, .5)): i = rows[row][k]; m.c[i] = mix(light, lacquer, r.random())
    for k in range(16): t = 2 * math.pi * k / 16; d = w * math.cos(t) + u * math.sin(t); m.dome(c + n * H * .90 + d * R * .885, d, .017, .014, [brass, srgb('dcbf86', .4)], 5, n, .1)
    for k in range(11):      # rope lacing, up and down between the hoops
        t0, t1, t2 = (2 * math.pi * (k + j) / 11 for j in (0, .5, 1))
        for a, b, e in ((t0, t1, 1), (t1, t2, -1)): m.strand([c + n * H * .78 * e * h + (w * math.cos(a + (b - a) * (.5 - h / 2)) + u * math.sin(a + (b - a) * (.5 - h / 2))) * R * q for h, q in ((1, .915), (0, 1.02), (-1, .915))], .011, .011, srgb('d3c4a0', .3), srgb('d3c4a0', .3), 3)
    def comma(base, x, y, s, turn, col, lift):
        """One of the three swirling commas of the mark."""
        a0 = math.radians(turn); pts, wide = [], []
        for i in range(8): v = i / 7; a = a0 + v * 2.15; q = s * (.46 + .46 * v ** .8); pts.append(base + (x * math.cos(a) + y * math.sin(a)) * q); wide.append(s * (.26, .56, .62, .54, .42, .28, .14, .02)[i])
        last = None
        for i, (q, z) in enumerate(zip(pts, wide)):
            d = (pts[min(i + 1, 7)] - pts[max(i - 1, 0)]).normalized(); o = x.cross(y).normalized(); g = d.cross(o).normalized() * z / 2; new = [m.vert(q + g, col, m.bone), m.vert(q + o * lift, col, m.bone), m.vert(q - g, col, m.bone), m.vert(q - o * lift, col, m.bone)]
            if last: m.join(last, new)
            else: m.f.append(tuple(new))
            last = new
        m.f.append(tuple(last))
    for k in range(3): comma(c + n * (H * 1.02), w, u, R * .56, 120 * k + 30, ink, .006)
    # straps over the shoulders
    cloth, cloth2 = srgb('b9ad9b', .6), srgb('8b8078', .6)
    for x in (-1, 1): m.band(curve([c + w * x * R * .90 + u * .02 + n * .06, V(x * .270, 1.22, .22), V(x * .165, 1.415, .10), V(x * .120, 1.465, -.05), V(0, 1.44, -.135)], 8), (x * .6, .3, -.5), .075, .020, cloth, cloth2); m.dome(c + w * x * R * .955 + u * .01 + n * .05, w * x, .040, .026, [hoop, brass], 7, n)
    # banner
    foot, top = V(.02, 1.02, -.165), V(.02, 2.42, -.40); up = (top - foot).normalized(); m.tube([(foot, .017, .017), (top + up * .05, .013, .013)], srgb('4b3a34', .7), 'Chest', 5); m.dome(top + up * .05, up, .026, .05, [brass, brass, srgb('dcbf86', .4)], 6, (0, 0, 1)); m.strand([top - V(.05, 0, 0), top + V(.36, 0, .01)], .011, .011, srgb('4b3a34', .7), srgb('4b3a34', .7), 4)
    pale, dusk = srgb('e6dabf', .8), srgb('a89c8a', .8); back = V(0, up.z, -up.y); grid = []
    for i in range(7):
        v = i / 6; col = mix(pale, dusk, .75 * v ** 2); col = srgb('3b3540', .8) if i == 6 or i == 5 and r.random() < .3 else col; grid.append([(top - up * (.03 + .74 * v) + V(.03 + .30 * k / 3, 0, 0) + back * (.030 * math.sin(v * 5 + k * 1.1) * (v + .2)) - up * (.035 * (k % 2) * (i == 6)), col) for k in range(4)])
    for off in (1, -1):
        ids = [[m.vert(q + back * off * .007, col, 'Chest') for q, col in row] for row in grid]
        for a, b in zip(ids, ids[1:]):
            for k in range(3): m.f.append((a[k], a[k + 1], b[k + 1], b[k])[::off])
        if off == 1: front = ids
    rim = lambda g: [row[0] for row in g] + g[-1][1:] + [row[-1] for row in g[-2::-1]] + g[0][-2:0:-1]
    a, b = rim(front), rim(ids); m.join(a, b)
    for side in (1, -1):
        for k in range(3): comma(top - up * .30 + V(.18, 0, 0) + back * side * .020, V(side, 0, 0), up, .115, 120 * k + 30, ink, .010)
    # drumsticks, turned in the fists so that both meet the skin at the moment of the beat
    pose = rig.solve({**DEFAULT, **beat(0, 0)}); bodyturn = pose['Chest'] @ rig.rest['Chest'].inverted()
    for f, x in (('Left', -1), ('Right', 1)):
        m.bone = f + 'Hand'; turn = pose[m.bone] @ rig.rest[m.bone].inverted(); goal = turn.inverted() @ (bodyturn @ B(c + n * (H + .02) + w * x * .11 + u * .02)); goal = V(-goal.x, goal.z, -goal.y); fist = V(x * .715, 1.345, .012); d = (goal - fist).normalized(); far = (goal - fist).length
        m.strand([fist - d * .10, fist + d * far * .5, fist + d * (far - .03)], .017, .020, srgb('8a6a4c', .7), srgb('d2b88c', .7), 6); m.dome(fist + d * (far - .06), d, .030, .06, [srgb('d2b88c', .7), srgb('e9d6ae', .7), srgb('e9d6ae', .7)], 7, (0, 1, .1), .4)
    return rig, finish('Drummer', [man, m.build('Bits', rig)], .72, .22), drummer_clips()


def beat(left, right, lean=0.0):
    """Both arms over the drum. 0: the stick is on the skin, 1: thrown up high."""
    def hand(x, k): return tuple(a + (b - a) * k for a, b in zip((x * .285, 1.150, .330), (x * .340, 1.80, .100)))
    return dict(hips=(0, -.07, 0), hr=(1 - lean * .3, 0, 0), spine=(3 - lean, 0, 0), head=(0, 0, 0), lf=(-.17, 0, .10), rf=(.17, 0, -.08), lfr=(0, -14), rfr=(0, 16), held=0.0, tw=0.0, lh=hand(-1, left), rh=hand(1, right), look=1.0)


def drummer_clips():
    ready = {**DEFAULT, **beat(.20, .20)}; low = dict(lh=(-.55, 1.15, .02), rh=(.55, 1.25, .06), held=0.0, tw=0.0, look=0.0)
    def idle(t): s = wave(t); p = {**DEFAULT, **beat(.20 + .03 * s, .20 + .03 * wave(t, .4))}; p.update(hips=(.012 * wave(t), -.07 + .010 * s, 0), spine=(3 + 1.5 * s, 0, 0), head=(2 * wave(t, .3), 8 * wave(t, .1), 0)); return p
    def march(t):
        a = 2 * math.pi * t; tap = [max(0, math.sin(a + q)) for q in (0, math.pi)]; p = {**DEFAULT, **beat(.10 + .34 * tap[0], .10 + .34 * tap[1])}
        def step(ph): s, k = math.sin(a + ph), math.cos(a + ph); up = max(0, -s); return up ** .8 * .36, k * .20 - .02 + .10 * up, (22 * up * (k < 0) - 12 * max(0, k) * up, 0)
        ly, lz, lr = step(0); ry, rz, rr = step(math.pi); p.update(lf=(-.13, ly, lz), rf=(.13, ry, rz), lfr=lr, rfr=rr, hips=(.02 * math.sin(a), -.055 + .030 * math.cos(2 * a), 0), hr=(-3, 5 * math.cos(a), 0), spine=(-5, -7 * math.cos(a), 0), head=(-3, 0, 4 * math.sin(a))); return p
    def drum(t):
        def arm(u): u %= 1; return float(np.interp(u, [0, .06, .30, .62, .86, 1], [0, .16, .55, .74, .60, 0]))
        l, r = arm(t), arm(t + .5); k = max(0, 1 - min(t % .5, .5 - t % .5) * 7); p = {**DEFAULT, **beat(l, r)}; p.update(hips=(.018 * math.cos(2 * math.pi * t), -.075 - .030 * k, 0), spine=(1 + 5 * k, 7 * math.cos(2 * math.pi * t), 0), head=(7 * k - 3, 0, 6 * math.cos(2 * math.pi * t))); return p
    def air(t): a = 2 * math.pi * t; return dict(DEFAULT, hips=(0, 0, 0), hr=(-18, 0, 0), spine=(-22, 10 * math.sin(a), 0), head=(-20, 0, 0), lf=(-.22, .28 + .10 * math.sin(a), .34), rf=(.24, .20 - .10 * math.sin(a), .20), **{**low, 'lh': (-.50, 1.55 + .12 * math.cos(a), .10), 'rh': (.52, 1.50 - .12 * math.cos(a), .16)})
    roll = [(0, ready), (8, {**beat(.55, .55, 4)}), (18, {**beat(1.12, 1.12, 17), 'hips': (0, -.03, -.05)}), (20, {**beat(1.18, 1.10, 19), 'hips': (0, -.03, -.05)})]
    for k in range(8): f = 22 + k * 2; l = k % 2 == 0; roll.append((f, {**beat(0 if l else .42, .42 if l else 0, -7), 'hips': (0, -.12, .04), 'spine': (9, 5 if l else -5, 0), 'head': (8, 0, 5 if l else -5)}, 'in' if k == 0 else 'lin'))
    fallen = dict(DEFAULT, tilt=-86.0, lift=.21, hips=(0, 0, 0), lf=(-.18, .02, .06), rf=(.20, .10, .10), **low)
    return [loop('Idle', 36, idle), loop('March', 24, march), act('Attack', *roll, (39, beat(.62, .62, 6)), (54, ready), marks=(20, 22, 54)),
        act('Stagger', (0, ready), (4, dict(hips=(0, -.12, -.16), hr=(-12, -12, 0), spine=(-22, -16, 10), head=(-18, 0, 10), rf=(.18, 0, -.44), lh=(-.50, 1.45, .10), rh=(.52, 1.35, .16)), 'out'), (18, ready)), loop('Air', 16, air), act('Down', (0, fallen), (2, {})),
        act('GetUp', (0, fallen), (12, dict(tilt=-6.0, lift=0.0, hips=(0, -.26, -.10), hr=(2, 0, 0), spine=(4, 0, 0), lf=(-.20, 0, .22), rf=(.20, 0, -.22), lh=(-.34, 1.05, .22), rh=(.34, 1.05, .22))), (20, dict(ready, tilt=0.0, look=1.0))), loop('Drum', 20, drum)]


# ---------------------------------------------------------------- Chochin
def chochin():
    rig = Beast(dict(Root=(None, (0, 0, 0), (0, 0, .2)), Body=('Root', (0, 1.27, 0), (0, 1.60, 0)), Lower=('Body', (0, 1.225, -.20), (0, 1.0, -.10)), Tongue=('Lower', (0, 1.14, .10), (0, 1.13, .30)), TongueTip=('Tongue', (0, 1.10, .33), (0, .86, .37))))
    m = Kit(); N = 18; wood, wood2, warm, hot = srgb('2b2428'), srgb('4a3d3c'), srgb('e9a55a', 0), srgb('ffdf9c', 0)
    def radius(y): t = (y - .985) / .60; return .165 + .118 * math.sin(math.pi * min(1, max(0, t))) ** .75
    def lip(a): return 1.145 + .10 * float(ease(12, 88, a))
    def paper(y, rib, k):
        t = abs((y - 1.285) / .30); c = mix(srgb('ffe9b4'), srgb('dcc6a0'), min(1, t ** 1.5)); q = np.array([[math.cos(6.283 * k / N) * 2, y * 3, math.sin(6.283 * k / N) * 2]]); soot = float(ease(.42, .75, grain(q, 1.6, 2))[0]) * .30 + max(0, (y - 1.43) / .15) * .60 * float(grain(q, 2.2, 5)[0] + .3)
        c = mix(c, srgb('5b4e4a'), min(.7, soot)); return mix(c, srgb('7a6048'), .50) if rib else c
    def half(up, ribs, bone):
        m.bone = bone; end = 1.575 if up else .995; rings = ribs * 2; first = last = None
        def ring(u, inner, jag):
            out = []
            for k in range(N):
                a = 360 * k / N; d = min(a, 360 - a); y0 = lip(d) + (.030 if k % 2 else -.026) * jag * (d < 80); y = y0 + (end - y0) * u; rib = round(u * rings) % 2 == 1 and not inner; q = radius(y) * (.90 if inner else 1) + (.009 if rib else 0); w = math.radians(a)
                out.append(m.vert((math.sin(w) * q, y, math.cos(w) * q), mix(hot, warm, u) if inner else mix(srgb('5a4238'), paper(y, rib, k), min(1, u * 9 + .3)), bone))
            return out
        for i in range(rings + 1):
            new = ring(i / rings, False, 1 - i / rings if i < 3 else 0)
            if last: m.join(last, new)
            else: first = new
            last = new
        m.f.append(tuple(last)); last = first
        for i in range(3): new = ring(i * .47, True, 1 - i * .5); m.join(last, new); last = new
        m.f.append(tuple(last))
    half(True, 5, 'Body'); half(False, 3, 'Lower')
    m.bone = 'Body'; m.tube([((0, 1.560, 0), .200, .200), ((0, 1.578, 0), .208, .208), ((0, 1.622, 0), .200, .200), ((0, 1.630, 0), .150, .150)], wood, 'Body', 12); m.strand(curve([(-.13, 1.61, 0), (-.125, 1.70, 0), (0, 1.755, 0), (.125, 1.70, 0), (.13, 1.61, 0)], 8), .013, .013, wood2, wood2, 4); m.tube([((-.025, 1.752, 0), .024, .024), ((.025, 1.752, 0), .024, .024)], srgb('8d7f6c'), 'Body', 6)
    m.bone = 'Lower'; m.tube([((0, 1.00, -.03), .040, .040, None, srgb('f0a04c', 0)), ((0, 1.05, -.03), .070, .070, None, srgb('ffc873', 0)), ((0, 1.11, -.03), .052, .052, None, srgb('ffe6a6', 0)), ((.010, 1.17, -.03), .022, .022, None, srgb('fff6d8', 0)), ((.004, 1.22, -.03), .003, .003, None, srgb('fff6d8', 0))], hot, 'Lower', 7)      # the ember
    # the eye
    m.bone = 'Body'; white, ink = srgb('fbf5e4', .3), srgb('1a151a', 0); c, look = V(0, 1.405, radius(1.405) - .012), V(0, .03, 1); m.dome(c, look, (.128, .112), .040, [srgb('2a2024', .6)] * 3, 12); m.dome(c + look * .008, look, (.112, .096), .052, [white] * 4, 12); q = c + look * .052 + V(0, -.008, 0); m.dome(q, look, .058, .014, [srgb('8a4a2c', 0), srgb('c07a3c', 0), srgb('c07a3c', 0)], 10); m.dome(q + look * .010, look, (.026, .034), .010, [ink] * 3, 8); m.dome(q + look * .018 + V(-.024, .026, 0), look, .014, .006, [srgb('ffffff', 0)] * 2, 5)
    m.strand([V(x, 1.405 + .118 * (1 - (x / .16) ** 2) - .045 * (x / .16) + .010, radius(1.47) + .034 - .55 * x * x) for x in np.linspace(-.145, .145, 7)], .010, .012, ink, ink, 4, 1.0, .017)      # a heavy brow
    # tongue
    path = curve([(0, 1.135, -.04), (0, 1.150, .12), (0, 1.155, .24), (0, 1.115, .335), (0, 1.01, .375), (0, .90, .365), (0, .815, .385), (0, .775, .425)], 14); rose, rose2 = srgb('a3525a', .5), srgb('c97f7c', .5)
    m.tube([(p, w, .017, 'Tongue' if p.z < .34 and p.y > 1.09 else 'TongueTip', mix(rose, rose2, i / 14)) for i, (p, w) in enumerate(zip(path, np.interp(np.linspace(0, 1, 15), [0, .3, .6, .85, 1], [.060, .068, .078, .064, .020])))], rose, 'Tongue', 6); m.strand([p + V(0, .013, .013) for p in path[3:12]], .006, .006, srgb('7a343f', 0), srgb('8f4a50', 0), 3, bones=['Tongue' if p.z < .34 and p.y > 1.09 else 'TongueTip' for p in path[3:12]])
    # lower cap and torn strips
    m.bone = 'Lower'; m.tube([((0, .945, 0), .130, .130), ((0, .952, 0), .172, .172), ((0, .990, 0), .180, .180), ((0, 1.006, 0), .168, .168)], wood, 'Lower', 12)
    for k in range(5):
        a = k * 1.257 + .628; c, d = math.sin(a), math.cos(a); l = (.24, .33, .20, .30, .26)[k]; w = (.095, .080, .10, .085, .09)[k]
        m.band([(c * .125, .965, d * .125), (c * .140, .965 - l * .4, d * .140), (c * (.140 + .05 * (k % 2)), .965 - l * .75, d * (.140 + .05 * (k % 2))), (c * .175 - d * w * .35, .965 - l, d * .175 + c * w * .35)], (d, 0, -c), [w, w, w * .96, w * .20], .009, srgb('cdb892', .6), srgb('f8ecd0', .6))
    return rig, finish('Chochin', [m.build('Bits', rig)], .82, .18), chochin_clips()


def chochin_clips():
    def hang(t, bob=.05, sway=6, lean=0.0, gape=17.0): return {'Body@': (.03 * wave(t, .25), bob * wave(t), 0), 'Body': (lean + 3 * wave(t, .2), 0, sway * wave(t)), 'Lower': (gape + 5 * wave(t, .4), 0, 0), 'Tongue': (4 * wave(t, .5), 0, 0), 'TongueTip': (-lean * .6 + 9 * wave(t, .3), 0, -sway * 1.6 * wave(t, -.12))}
    def march(t): return hang(t, .07, 11, 17, 24) | {'Body': (17 + 5 * wave(2 * t), 7 * wave(t, .25), 11 * wave(t)), 'Body@': (.05 * wave(t, .25), .06 * wave(2 * t), 0), 'TongueTip': (22 + 14 * wave(2 * t, .3), 0, -16 * wave(t, -.12))}
    def air(t): return {'Body': (30 * wave(t), 40 * wave(t, .25), 34 * wave(t, .1)), 'Lower': (26 + 16 * wave(2 * t), 0, 0), 'Tongue': (-20 + 20 * wave(2 * t, .3), 0, 0), 'TongueTip': (-40 + 40 * wave(2 * t, .5), 0, 30 * wave(t))}
    burst = [(0, hang(0))]      # each shake wider than the one before
    for k in range(1, 12): f = 3 * k; u = f / 33; s = 1 + .38 * u ** 1.5 + (.05 * u if k % 2 else 0); burst.append((f, {'Body@': (.045 * u * (-1) ** k, .10 * u, 0), 'Body': (-14 * u, 5 * u * (-1) ** k, 11 * u * (-1) ** (k // 2)), 'Body*': (s, 1 + .22 * u, s), 'Lower': (9 + 34 * u, 0, 0), 'Tongue': (-10 * u, 12 * u * (-1) ** k, 0), 'TongueTip': (-46 * u + 16 * u * (-1) ** k, 0, 0)}, 'lin'))
    big = {**burst[-1][1], 'Body*': (1.46, 1.26, 1.46), 'Lower': (48, 0, 0)}; flat = {'Body': (16, 24, 82), 'Body@': (0, -.92, 0), 'Lower': (16, 0, 0), 'Tongue': (0, 26, 0), 'TongueTip': (-52, 0, 14)}
    return [loop('Idle', 48, hang), loop('March', 28, march), act('Attack', *burst[:-1], (33, {**burst[-1][1], 'Body*': (1.42, 1.24, 1.42)}, 'lin'), (34, big, 'lin'), (40, {**hang(0), 'Body*': (.86, .92, .86), 'Body': (10, 0, 0), 'Lower': (2, 0, 0)}, 'out'), (50, {**hang(0), 'Body*': (1, 1, 1)}), marks=(33, 34, 50)),
        act('Stagger', (0, hang(0)), (4, {'Body': (-30, 14, 20), 'Body@': (0, .06, -.18), 'Lower': (36, 0, 0), 'Tongue': (-16, 0, 0), 'TongueTip': (-60, 0, 20)}, 'out'), (10, {'Body': (12, -4, -10), 'Body@': (0, -.03, -.04), 'Lower': (4, 0, 0), 'TongueTip': (30, 0, -10)}), (18, hang(0))), loop('Air', 16, air), act('Down', (0, flat), (2, {})),
        act('GetUp', (0, flat), (8, {'Body': (-6, 10, 30), 'Body@': (0, -.52, 0), 'Lower': (28, 0, 0), 'TongueTip': (-10, 0, 0)}), (14, {'Body': (0, 0, -14), 'Body@': (0, .08, 0), 'Lower': (6, 0, 0)}), (20, hang(0)))]


# ---------------------------------------------------------------- Kappa
def pair(f): return {k: v for s, x in (('Left', -1), ('Right', 1)) for k, v in f(s, x).items()}


def polygon(seed, seeds, r, sides=16):
    """The plate around one seed: a disc cut half way towards every other seed."""
    p = [(math.cos(2 * math.pi * k / sides) * r, math.sin(2 * math.pi * k / sides) * r) for k in range(sides)]
    for o in seeds:
        if o == seed: continue
        n = (o[0] - seed[0], o[1] - seed[1]); c = (n[0] * (o[0] + seed[0]) + n[1] * (o[1] + seed[1])) / 2; out = []
        for a, b in zip(p, p[1:] + p[:1]):
            da, db = n[0] * a[0] + n[1] * a[1] - c, n[0] * b[0] + n[1] * b[1] - c
            if da <= 0: out.append(a)
            if da * db < 0: u = da / (da - db); out.append((a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u))
        p = out
    keep = []
    for q in p:
        if all(math.dist(q, o) > .10 for o in keep): keep.append(q)
    return keep


def kappa():
    rig = Beast(dict(Root=(None, (0, 0, 0), (0, 0, .2)), Body=('Root', (0, .62, -.04), (0, .84, .02)), Head=('Body', (0, .90, .08), (0, 1.16, .12)), Jaw=('Head', (0, .955, .20), (0, .93, .38)), **pair(lambda s, x: {
        s + 'Arm': ('Body', (x * .25, .80, .06), (x * .39, .60, .05)), s + 'Fore': (s + 'Arm', (x * .39, .60, .05), (x * .44, .34, .20)), s + 'Thigh': ('Body', (x * .14, .42, .01), (x * .21, .27, .12)), s + 'Shin': (s + 'Thigh', (x * .21, .27, .12), (x * .20, .08, .01)), s + 'Foot': (s + 'Shin', (x * .20, .08, .01), (x * .24, .03, .20))})),
        {s + 'Leg': (s + 'Thigh', s + 'Shin', s + 'Foot', (x * .22, 0, .08)) for s, x in (('Left', -1), ('Right', 1))})
    parts = [egg((0, .60, .0), (.255, .27, .20), (8, 0, 0)), egg((0, .53, .07), (.225, .20, .17)), limb((0, .80, .05, .13), (0, .96, .12, .11)), egg((0, 1.050, .125), (.205, .165, .190)), egg((0, .985, .225), (.145, .080, .105))]
    for x in (-1, 1):
        parts += [limb((x * .20, .80, .05, .10), (x * .38, .61, .05, .072), (x * .43, .42, .16, .058)), limb((x * .13, .43, .01, .125), (x * .21, .27, .12, .095), (x * .20, .10, .02, .062))]
        parts += [limb((x * .43, .42, .16, .056), (x * .44, .36, .185, .042)), limb((x * .205, .060, .0, .060), (x * .22, .040, .09, .042))]
    def who(p):
        ax = abs(p[:, 0]); x = np.where(p[:, 0] < 0, 'Left', 'Right'); q = np.stack((ax, p[:, 1], p[:, 2]), 1)
        near = nearest(q, ['Body', 'Head', 'Arm', 'Fore', 'Thigh', 'Shin', 'Foot'], dict(Body=((0, .74, 0), (0, .54, .02), 2.1), Head=((0, 1.0, .12), (0, 1.12, .14), 1.35), Arm=((.27, .77, .06), (.38, .62, .05), .9), Fore=((.40, .57, .06), (.45, .29, .24), .9), Thigh=((.15, .39, .03), (.21, .28, .11), 1.0), Shin=((.21, .24, .11), (.20, .11, .02), .8), Foot=((.20, .04, .0), (.24, .02, .24), .75)))
        return np.where(np.isin(near, ['Body', 'Head']), near, np.char.add(x, near))
    def paint(p, n):
        ax = abs(p[:, 0]); c = np.tile(rgb('8b9a80'), (len(p), 1)); c = lay(c, ease(.45, .75, grain(p, 9, 1)) * .55, rgb('66755f')); c = lay(c, ease(.2, .9, n[:, 1]) * .45, rgb('a9b698')); c = lay(c, ease(-.1, -.8, n[:, 1]) * .55, rgb('4d5a50'))
        belly = ease(.19, .13, ax) * ease(.15, .55, n[:, 2]) * ease(.36, .42, p[:, 1]) * ease(.90, .84, p[:, 1]); c = lay(c, belly, rgb('d9cfae')); c = lay(c, ease(1.01, .97, p[:, 1]) * ease(.16, .24, p[:, 2]) * (p[:, 1] > .88) * .8, rgb('c3c0a0'))
        low = np.maximum(ease(.42, .30, p[:, 1]) * (ax > .33), ease(.10, .03, p[:, 1])); return lay(c, low * .65, rgb('4a5850'))
    body = sculpt(rig, merge(.045, *parts), (-.60, -.03, -.30), (.60, 1.25, .45), .014, 1500, who, paint, .8, lambda p: .5 * ((p[:, 1] > .93) | (p[:, 1] < .06) | ((abs(p[:, 0]) > .33) & (p[:, 1] < .40)))); skin = Skin(body); m = Kit(); r = random.Random(3)
    # shell: a dark dome, raised plates with a lighter crown, a rim of small scutes
    m.bone = 'Body'; mid, out, up, side = V(0, .655, -.075), V(0, .40, -.917).normalized(), V(0, .917, .40).normalized(), V(1, 0, 0)
    def on(u, v, lift=0.0): k = math.sqrt(max(0, 1 - min(1, u * u + v * v))); return mid + side * u * (.375 + lift) + up * v * (.435 + lift) + out * k * (.285 + lift)
    seam, brown, pale = srgb('26231f', .9), srgb('6f6248', .7), srgb('b3a176', .7); rings = [[m.vert(on(math.cos(a) * q, math.sin(a) * q), seam, 'Body') for a in (2 * math.pi * k / 14 for k in range(14))] for q in (1.0, .82, .5)]; m.join(rings[0], rings[1]); m.join(rings[1], rings[2]); m.f.append(tuple(rings[2])); m.f.append(tuple(rings[0]))
    seeds = [(0, -.60), (0, -.20), (0, .21), (0, .62)] + [(x * .50, y) for x in (-1, 1) for y in (-.40, .02, .44)]
    for q in seeds:
        poly = polygon(q, seeds, .84); c = (sum(a for a, _ in poly) / len(poly), sum(b for _, b in poly) / len(poly)); tint = r.uniform(-.10, .16); lo, hi = mix(brown, seam, max(0, -tint) * 3), mix(brown, pale, .45 + tint * 2)
        a, b, d = ([m.vert(on(c[0] + (u - c[0]) * k, c[1] + (v - c[1]) * k, l), col, 'Body') for u, v in poly] for k, l, col in ((.93, -.004, lo), (.80, .026, mix(lo, hi, .55)), (.40, .036, hi))); m.join(a, b); m.join(b, d); m.fan(d, on(*c, .040), mix(hi, pale, .5))
    for k in range(18):
        a0, a1 = (2 * math.pi * (k + j) / 18 for j in (.05, .95)); col = mix(brown, pale, .30 + .3 * (k % 2)); q = [m.vert(on(math.cos(a) * w, math.sin(a) * w, l) + (V(0, 0, 0) if l < .05 else -out * .035), c, 'Body') for w, l, c in ((.84, .008, brown), (1.0, .050, col)) for a in (a0, a1)] + [m.vert(on(math.cos(a) * .97, math.sin(a) * .97, -.01) - out * .045, seam, 'Body') for a in (a0, a1)]
        m.f += [(q[0], q[1], q[3], q[2]), (q[2], q[3], q[5], q[4]), (q[4], q[5], q[1], q[0]), (q[0], q[2], q[4]), (q[1], q[5], q[3])]
    for y in (.47, .57, .67): m.stroke(skin, [(-.15, y + .012, 0), (0, y - .008, 0), (.15, y + .012, 0)], .014, srgb('8d8262', 0), n=5, thick=.005, taper=(.3, .3), look=(0, 0, 1))      # belly plates
    # beak, eyes
    m.bone = 'Head'; horn, horn2 = srgb('8f7c50', .8), srgb('cdb884', .8); m.tube([((0, .990, .230), .118, .062, None, horn2), ((0, .986, .310), .094, .052, None, horn2), ((0, .964, .375), .052, .037, None, horn), ((0, .922, .408), .014, .012, None, srgb('4a3f2c', .8))], horn, 'Head', 9)
    for x in (-1, 1):
        q, n = skin.hit((x * .092, 1.075, .28), (x * .28, .06, 1)); n = (n + V(x * .15, .05, 1.0)).normalized(); m.dome(q, n, .070, .022, [srgb('2b332c', .4)] * 3, 10); m.dome(q + n * .004, n, .061, .038, [srgb('f7f0d8', 0)] * 4, 10); e = q + n * .038 + V(-x * .012, -.006, 0); m.dome(e, n, (.026, .034), .008, [srgb('15120f', 0)] * 3, 8, sink=1.2); m.dome(e + n * .007 + V(-.010, .012, 0), n, .010, .004, [srgb('ffffff', 0)] * 2, 5)
        m.dome(q + V(x * .006, .054, 0) - n * .006, n, (.075, .034), .050, [srgb('5f6e58', .7), srgb('7c8b72', .7), srgb('93a288', .7)], 9, (-x * .38, 1, 0)); m.dome((x * .032, 1.012, .335), (x * .5, .7, .5), .010, .003, [srgb('2a2418', 0)] * 2, 4)
    m.bone = 'Jaw'; m.tube([((0, .940, .195), .096, .032, None, horn), ((0, .932, .290), .074, .026, None, horn), ((0, .918, .355), .028, .014, None, mix(horn, seam, .4))], horn, 'Jaw', 7)
    green, fin, dark = srgb('66755f', .8), srgb('b9c9a6', .8), srgb('46554c', .8)
    for f, x in (('Left', -1), ('Right', 1)): m.bone = f + 'Fore'; m.web((x * .44, .365, .185), (x * .14, -1, .42), (.85 * x, .10, .75), .165, .190, .046, green, fin, dark); m.bone = f + 'Foot'; m.web((x * .218, .030, .07), (x * .26, -.05, 1), (1, 0, 0), .200, .225, .052, green, fin, dark)
    # the dish, its water and the hair around it
    m.bone = 'Head'; top = V(0, 1.200, .105); tilt = V(0, 1, .24).normalized(); clay, water = srgb('d9cfb6', .7), srgb('9fc6c4', 0); m.dome(top - tilt * .035, tilt, .160, .036, [srgb('8f8570', .7), clay, clay], 14, (0, 0, 1), .5)
    fwd = V(0, 0, 1); a, b, c = (m.loop(top + tilt * h, V(1, 0, 0), tilt.cross(V(1, 0, 0)), q, q, 14, col) for q, h, col in ((.160, -.020, clay), (.170, .014, srgb('efe6cf', .7)), (.138, .012, clay))); m.join(a, b); m.join(b, c); d = m.loop(top + tilt * .006, V(1, 0, 0), tilt.cross(V(1, 0, 0)), .132, .132, 14, srgb('6fa3a6', 0)); m.join(c, d); m.fan(d, top + tilt * .010, water)
    m.band([top + tilt * .015 + V(math.sin(t) * .092, -.022 * math.cos(t), math.cos(t) * .092) for t in np.linspace(-1.5, .6, 7)], (0, 0, 1), [.006, .026, .038, .040, .034, .022, .004], .004, srgb('f6ffff', 0), srgb('f6ffff', 0)); m.dome(top + tilt * .012 + V(.050, 0, -.055), tilt, .016, .004, [srgb('f6ffff', 0)] * 2, 5, (0, 0, 1))
    for k in range(19):
        a = 2 * math.pi * (k + .5) / 19; c, d = math.sin(a), math.cos(a); front = max(0, d); l = (.225 - .165 * front ** 1.5) * r.uniform(.85, 1.2); hair = srgb(('231f29', '2f2935', '453c4c')[k % 3], .7); m.tuft(top + V(c * .150, -.012 - .024 * d, d * .150), (c * .82, -.62, d * .82), l, .070, .024, hair, srgb('1b1820', .7), (c * .02, -l * .42, d * .02), (c, .8, d), .85)
    return rig, finish('Kappa', [body, m.build('Bits', rig)], .62, .20), kappa_clips()


def kappa_clips():
    legs = {'LeftLeg': (0, 0, 0, 0, 1), 'RightLeg': (0, 0, 0, 0, 1)}; stand = {**legs, 'Body': (0, 0, 0), 'Body@': (0, 0, 0), 'Head': (0, 0, 0), 'Jaw': (0, 0, 0), **pair(lambda s, x: {s + 'Arm': (0, 0, 0), s + 'Fore': (0, 0, 0)})}
    def curl(turn=0.0, k=1.0): return {'Body': (turn, 0, 0), 'Body@': (0, -.12 * k, .02), 'Head': (48 * k, 0, 0), 'Head@': (0, -.21 * k, -.07 * k), 'Head*': (1 - .26 * k,) * 3, 'Jaw': (0, 0, 0), **pair(lambda s, x: {s + 'Arm': (-46 * k, 0, x * 34 * k), s + 'Arm@': (-x * .07 * k, -.03 * k, .03 * k), s + 'Arm*': (1 - .36 * k,) * 3, s + 'Fore': (-78 * k, 0, x * 64 * k), s + 'Thigh': (-86 * k, 0, x * 4 * k), s + 'Thigh@': (0, .07 * k, .05 * k), s + 'Thigh*': (1 - .36 * k,) * 3, s + 'Shin': (118 * k, 0, 0), s + 'Foot': (24 * k, 0, 0), s + 'Leg': (0, 0, 0, 0, 1 - k)})}
    def idle(t): return {**stand, 'Body@': (0, -.045 + .012 * wave(t), .01), 'Body': (15 + 2 * wave(t, .1), 0, 2.5 * wave(t, .25)), 'Head': (-15 + 3 * wave(t, -.15), 9 * wave(t, .3), -4 * wave(t, .25)), 'Jaw': (4 + 4 * wave(t, .4), 0, 0), **pair(lambda s, x: {s + 'Arm': (4 * wave(t, .1), 0, -x * (3 + 4 * wave(t))), s + 'Fore': (-26 + 8 * wave(t, .2 + .1 * x), 0, 0)})}
    def trot(t):
        def foot(p): p %= 1; return (0, 0, .15 - .60 * p, 0, 1) if p < .5 else (0, .13 * math.sin(math.pi * (p - .5) * 2), -.15 + .30 * ease(.5, 1, p), 16 * math.cos(math.pi * (p - .5) * 2), 1)
        return {'Body@': (.045 * wave(t, .08), .025 * wave(2 * t, .15) - .03, 0), 'Body': (24, 9 * wave(t, .25), 12 * wave(t, .08)), 'Head': (-20 + 4 * wave(2 * t), -8 * wave(t, .25), -10 * wave(t, .04)), 'Jaw': (10 + 6 * wave(2 * t, .3), 0, 0), 'LeftLeg': foot(t), 'RightLeg': foot(t + .5), **pair(lambda s, x: {s + 'Arm': (26 * x * wave(t, .25) - 10, 0, -x * 9), s + 'Fore': (-66 + 14 * x * wave(t, .3), 0, 0)})}
    def limp(t, k): return pair(lambda s, x: {s + 'Arm': (-40 + k * wave(2 * t, .2 * x), 0, -x * (50 + k * wave(2 * t, .3 + .1 * x))), s + 'Fore': (-30 + k * wave(2 * t, .5 + .2 * x), 0, 0), s + 'Thigh': (-40 + k * wave(2 * t, .25 * x), 0, -x * 16), s + 'Shin': (50 + k * wave(2 * t, .1 + .25 * x), 0, 0), s + 'Foot': (-20 + k * .6 * wave(2 * t, .4), 0, 0), s + 'Leg': (0, 0, 0, 0, 0)})
    def dizzy(t): return {'Body': (-116 + 5 * wave(t), 12 * wave(t, .25), 13 * wave(t)), 'Body@': (.02 * wave(t), -.315, .06), 'Head': (-14 + 10 * wave(t, .3), 22 * wave(t), 14 * wave(t, .25)), 'Jaw': (16 + 6 * wave(2 * t), 0, 0), **limp(t, 26)}
    def air(t): return {'Body': (14 * wave(t), 22 * wave(t, .25), 24 * wave(t, .1)), 'Body@': (0, .12, 0), 'Head': (-24 + 12 * wave(2 * t), 14 * wave(t), 0), 'Jaw': (22, 0, 0), **limp(t, 34)}
    flat = {**dizzy(0), 'Body': (-116, 0, 4), 'Head': (-20, 34, 10), 'Jaw': (12, 0, 0), **limp(.12, 10)}; hit = dict(LeftLeg=(0, 0, .02, 0, 1), RightLeg=(.02, 0, -.12, 0, 1))
    return [loop('Idle', 40, idle), loop('March', 18, trot),
        act('Attack', (0, idle(0)), (6, {'Body@': (0, .03, -.02), 'Body': (-8, 0, 0), 'Head': (-12, 0, 0), 'Jaw': (20, 0, 0)}), (18, {**curl(12, .82), 'LeftLeg': (0, 0, .02, 0, 1), 'RightLeg': (0, 0, .02, 0, 1), 'Body@': (0, -.21, -.06)}), (24, {**curl(-8, 1), 'Body@': (0, -.13, -.04), 'LeftLeg': (0, 0, .02, 0, .4), 'RightLeg': (0, 0, .02, 0, .4)}, 'in'), (30, curl(0)), marks=(18, 24, 30)),
        act('Stagger', (0, idle(0)), (4, {'Body': (-22, 14, 10), 'Body@': (0, -.03, -.10), 'Head': (-26, 0, 14), 'Jaw': (26, 0, 0), 'LeftArm': (-40, 0, 40), 'RightArm': (-30, 0, -52), **hit}, 'out'), (10, {'Body': (8, -4, -4), 'Head': (14, 0, -6), 'Jaw': (6, 0, 0)}), (18, idle(0))),
        loop('Air', 16, air), act('Down', (0, flat), (2, {})), act('GetUp', (0, flat), (6, {'Body': (-70, 0, 34), 'Body@': (0, -.30, .04), 'Head': (30, 0, 0)}), (13, {**stand, 'Body': (26, 0, -8), 'Body@': (0, -.15, .02), 'Head': (-20, 0, 0), **pair(lambda s, x: {s + 'Arm': (-30, 0, -x * 18), s + 'Thigh': (0, 0, 0), s + 'Shin': (0, 0, 0), s + 'Foot': (0, 0, 0)})}), (20, idle(0))),
        loop('Roll', 12, lambda t: curl(360 * t)), loop('Dizzy', 24, dizzy)]


# ---------------------------------------------------------------- Toad
def toad():
    rig = Beast(dict(Root=(None, (0, 0, 0), (0, 0, .2)), Body=('Root', (0, .46, -.36), (0, .46, -.16)), Bulk=('Body', (0, .10, -.10), (0, .60, -.10)), Head=('Bulk', (0, .96, .22), (0, 1.02, .78)), Throat=('Head', (0, .82, .44), (0, .70, .80)), **pair(lambda s, x: {
        s + 'Arm': ('Body', (x * .44, .66, .34), (x * .74, .46, .24)), s + 'Fore': (s + 'Arm', (x * .74, .46, .24), (x * .64, .11, .54)), s + 'Hand': (s + 'Fore', (x * .64, .11, .54), (x * .66, .03, .80)),
        s + 'Thigh': ('Body', (x * .36, .46, -.42), (x * .80, .58, -.02)), s + 'Shin': (s + 'Thigh', (x * .80, .58, -.02), (x * .74, .13, -.44)), s + 'Foot': (s + 'Shin', (x * .74, .13, -.44), (x * .90, .03, .04))})),
        {n: (s + a, s + b, s + c, (x * u, 0, w)) for s, x in (('Left', -1), ('Right', 1)) for n, a, b, c, u, w in ((s + 'Fronts', 'Arm', 'Fore', 'Hand', .65, .70), (s + 'Hinds', 'Thigh', 'Shin', 'Foot', .86, -.06))})
    parts = [egg((0, .70, -.14), (.58, .49, .76), (-20, 0, 0)), egg((0, .52, .20), (.55, .44, .50)), egg((0, .46, -.58), (.42, .36, .34)), egg((0, 1.02, .46), (.56, .27, .47), (5, 0, 0)), egg((0, .80, .54), (.45, .25, .36))]; hinds = []      # the hind legs are a skin of their own, or knee and elbow would grow together
    for x in (-1, 1):
        hinds += [limb((x * .36, .46, -.44, .25), (x * .78, .58, -.05, .190)), limb((x * .80, .57, -.03, .15), (x * .75, .17, -.43, .095)), limb((x * .75, .10, -.44, .085), (x * .86, .06, -.12, .080))] + [limb((x * .86, .055, -.14, .055), (x * u, .030, w, .030), (x * u, .034, w + .02, .040)) for u, w in ((.70, .16), (.90, .22), (1.08, .10))]
        parts += [egg((x * .32, 1.27, .46), (.175, .165, .19)), limb((x * .42, .68, .32, .20), (x * .74, .46, .24, .135), (x * .64, .14, .54, .095)), limb((x * .64, .09, .54, .085), (x * .65, .055, .66, .07))]
        parts += [limb((x * .65, .055, .64, .05), (x * u, .030, w, .028), (x * u, .034, w + .02, .038)) for u, w in ((.48, .80), (.62, .92), (.78, .88), (.88, .72))]
    lips = lambda p: .955 - .105 * np.clip(abs(p[:, 0]) / .50, 0, 1) ** 2      # a broad mouth with sulking corners
    segs = dict(Bulk=((0, .72, -.30), (0, .60, .20), 3.6), Head=((0, 1.05, .30), (0, 1.02, .66), 3.0), Arm=((.52, .60, .32), (.74, .47, .24), 1.25), Fore=((.74, .42, .28), (.65, .15, .50), 1.0), Hand=((.64, .07, .56), (.66, .03, .90), .95), Thigh=((.50, .50, -.34), (.80, .58, -.03), 1.5), Shin=((.80, .50, -.10), (.75, .20, -.40), 1.05), Foot=((.75, .08, -.42), (.89, .03, .20), 1.0))
    def who(p, own=('Bulk', 'Head', 'Arm', 'Fore', 'Hand')):
        q = np.stack((abs(p[:, 0]), p[:, 1], p[:, 2]), 1); near = nearest(q, list(own), segs); near = np.where((p[:, 2] > .42) & (p[:, 1] > .62) & (q[:, 0] < .42) & (p[:, 1] < lips(p) - .015), 'Throat', near); near = np.where((near == 'Head') & (p[:, 1] < .80), 'Bulk', near)
        return np.where(np.isin(near, ['Bulk', 'Head', 'Throat']), near, np.char.add(np.where(p[:, 0] < 0, 'Left', 'Right'), near))
    def legs(p): return who(p, ('Thigh', 'Shin', 'Foot'))
    def paint(p, n, who=who):
        b = np.char.replace(np.char.replace(who(p), 'Left', ''), 'Right', ''); trunk = np.isin(b, ['Bulk', 'Head', 'Throat']); ax = abs(p[:, 0]); c = np.tile(rgb('6f8987'), (len(p), 1)); c = lay(c, ease(.2, .95, n[:, 1]) * .5, rgb('93a8a0')); c = lay(c, ease(.48, .56, grain(p, 4.2, 4)) * ease(-.1, .3, n[:, 1]) * .95, rgb('35474c'))
        c = lay(c, trunk * ease(.09, .05, abs(ax - .20 - .10 * p[:, 2])) * ease(.3, .7, n[:, 1]) * (p[:, 2] < .30) * .6, rgb('b4bfa8'))      # two pale lines down the back
        pale = trunk * ease(.10, .02, p[:, 1] - lips(p) + .07) * ease(-.15, .30, p[:, 2] * .9 + (.55 - p[:, 1])) * ease(.60, .44, ax); c = lay(c, pale, rgb('ddd3b6')); c = lay(c, pale * ease(.58, .74, grain(p, 8, 2)) * .5, rgb('9a9683')); c = lay(c, pale * ease(.50, .30, p[:, 1]) * .5, rgb('a39a84'))
        band = np.where(np.isin(b, ['Thigh', 'Shin', 'Fore']), ease(.35, .8, np.sin(p @ np.array((9., 6., 17.)) + 3 * grain(p, 5, 7))), 0); c = lay(c, band * .7, rgb('3f5358')); return lay(c, ease(.14, .02, p[:, 1]) * .5, rgb('4a5a5a'))
    body = sculpt(rig, merge(.07, *parts), (-1.24, -.04, -1.02), (1.24, 1.56, 1.08), .028, 1320, who, paint, .9, lambda p: .5 * ((p[:, 1] > 1.10) | (p[:, 1] < .12) | (p[:, 2] > .80)), 2); skin = Skin(body); haunch = sculpt(rig, merge(.05, *hinds), (-1.24, -.04, -.80), (1.24, .86, .36), .024, 640, legs, lambda p, n: paint(p, n, legs), .9, lambda p: .4 * (p[:, 1] < .12), 2); m = Kit(); r = random.Random(8); m.bone = 'Head'; ink = srgb('1f2226', 0)
    m.stroke(skin, [(math.sin(a) * .56, .955 - .105 * min(1, abs(math.sin(a)) * 1.12) ** 2, .46 + math.cos(a) * .46) for a in np.linspace(-1.30, 1.30, 11)], .046, ink, n=20, thick=.012, taper=(.3, .3), look=lambda p: (p.x, 0, max(.05, p.z - .40)))
    for x in (-1, 1):
        look = V(x * .62, .26, .74).normalized(); q, _ = skin.hit((x * .32, 1.28, .46), look); q -= look * .030; m.dome(q, look, .142, .060, [srgb('2b3a3c', .6)] * 3, 11); m.dome(q + look * .012, look, .122, .078, [srgb('9c6f2c', 0), srgb('c9983f', 0), srgb('e2bd63', 0), srgb('e2bd63', 0)], 11); m.dome(q + look * .076, look, (.078, .027), .020, [ink] * 3, 9, sink=1.4); m.dome(q + look * .086 + V(-.040, .040, 0), look, .020, .010, [srgb('fffdf2', 0)] * 2, 5)
        m.dome(q + V(0, .098, 0) - look * .012, look, (.156, .072), .108, [srgb('4f6668', .8), srgb('6f8987', .8), srgb('7f9792', .8)], 9, (-x * .24, 1, 0))      # a sleepy lid
        q, n = skin.hit((x * .10, 1.075, .9), (x * .2, .25, 1)); m.dome(q, n, (.022, .015), .004, [ink] * 2, 6)
    for k in range(26):      # warts, fat behind the eyes and small on the back
        x = (-1) ** k; big = k < 2; z = .10 if big else r.uniform(-.80, .22); a = .62 if big else r.uniform(.05, 1.10); q, n = skin.hit((0, .62, z), (x * math.sin(a), math.cos(a), -.10)); s = .085 if big else r.uniform(.034, .064); m.bone = 'Bulk'
        if q.z < .30 or q.y < 1.0: m.dome(q, n, (s, s * (1.5 if big else 1)), s * .62, [srgb('587072', .7), srgb('7f9890', .7), srgb('b9c2a6', .7)], 7, (0, 0, 1))
    over = Skin(haunch)
    for x in (-1, 1):
        for q, l, b in (((.80, .64, -.10), (.6, .7, .2), 'Thigh'), ((.66, .66, -.22), (.4, .9, 0), 'Thigh'), ((.62, .62, .28), (.6, .7, .2), 'Arm')): m.bone = ('Left' if x < 0 else 'Right') + b; q, n = (skin if b == 'Arm' else over).hit((x * q[0], q[1], q[2]), (x * l[0], l[1], l[2])); m.dome(q, n, .046, .028, [srgb('587072', .7), srgb('a9b69f', .7)], 6, (0, 0, 1))
    # the sacred rope: two twisted strands around the neck, folded paper hanging from it
    m.bone = 'Bulk'; mid, w = V(0, .86, .33), V(0, .640, -.768); axis = V(0, .768, .640); straw, straw2 = srgb('a58c5c', .8), srgb('dcc894', .8); n = 32; ring = []
    for k in range(n): a = 2 * math.pi * k / n; d = V(math.cos(a), 0, 0) + w * math.sin(a); q, _ = skin.hit(mid, d); ring.append((q, d))
    ring = [(ring[k - 1][0] * .25 + ring[k][0] * .5 + ring[(k + 1) % n][0] * .25, ring[k][1]) for k in range(n)]
    for strand in (0, math.pi): m.strand([q + d * .040 + (d * math.cos(k * math.pi / 2 + strand + .4) + axis * math.sin(k * math.pi / 2 + strand + .4)) * .036 for k in range(n + 1) for q, d in [ring[k % n]]], .046, .046, straw2 if strand else straw, straw2 if strand else straw, 5)
    for a in (-90, -52, -128, -18, -162):
        q, d = ring[round(a / 360 * n) % n]; s = axis.cross(d).normalized(); s = s if s.x > 0 else -s; o = V(d.x, 0, max(.25, d.z + .5)).normalized(); s = (s - o * s.dot(o)).normalized(); s = V(s.x, s.y * .2, s.z).normalized(); q = q + d * .070 + o * .03; c0, c1 = srgb('fffaf0', .7), srgb('e2dac8', .7)
        for i, (x0, x1) in enumerate(((.045, -.015), (.050, -.030), (.030, -.055))): m.band([q + s * x0 - V(0, .02 + i * .092, 0) + o * .012 * i, q + s * x1 - V(0, .125 + i * .092, 0) + o * (.012 * i + .020)], s, .098, .010, c0 if i % 2 == 0 else c1, c1 if i % 2 == 0 else c0)
    return rig, finish('Toad', [body, haunch, m.build('Bits', rig)], .60, .34), toad_clips()


def toad_clips():
    feet = {s + n: (0, 0, 0, 0, 1) for s in ('Left', 'Right') for n in ('Fronts', 'Hinds')}; stand = {**feet, 'Body': (0, 0, 0), 'Body@': (0, 0, 0), 'Bulk*': (1, 1, 1), 'Head': (0, 0, 0), 'Throat*': (1, 1, 1)}
    def both(n, x, y, z, pitch=0, hold=1): return {'Left' + n: (-x, y, z, pitch, hold), 'Right' + n: (x, y, z, pitch, hold)}
    def squash(k): w = 1 + (1 - k) * .42; return (w, k, w)
    def idle(t): s = .5 - .5 * math.cos(2 * math.pi * t); return {**stand, 'Bulk*': squash(1 + .018 * wave(t)), 'Head': (-2 * s, 0, 0), 'Throat*': (1 + .16 * s, 1 + .30 * s, 1 + .55 * s)}
    def hop(t):
        a = math.sin(math.pi * (t - .20) / .48) if .20 < t < .68 else 0; f = lambda xs, ys: float(np.interp(t, xs, ys))
        return {'Body@': (0, .40 * a + f([0, .10, .22, .66, .76, 1], [-.03, -.06, 0, 0, -.07, -.03]), f([0, .12, .3, .7, 1], [0, -.07, .05, .05, 0])), 'Bulk*': squash(f([0, .10, .24, .55, .68, .78, .90, 1], [.90, .82, 1.08, 1.0, .98, .76, .96, .90])), 'Body': (f([0, .10, .26, .50, .68, .80, 1], [0, 4, -17, -4, 9, 3, 0]), 0, 0), 'Head': (f([0, .2, .4, .7, .85, 1], [0, -6, 6, -10, 5, 0]), 0, 0), 'Throat*': (1.05, 1 + .2 * a, 1 + .3 * a),
            **both('Fronts', .02 * a, f([0, .14, .30, .52, .66, 1], [0, 0, .30, .24, 0, 0]), f([0, .14, .34, .60, .68, 1], [0, 0, .02, .22, .14, 0]), f([0, .14, .28, .55, .66, 1], [0, 0, 40, -10, 0, 0])), **both('Hinds', 0, f([0, .16, .26, .40, .55, .72, 1], [0, 0, .13, .34, .28, 0, 0]), f([0, .22, .38, .58, .72, 1], [0, 0, -.38, -.05, 0, 0]), f([0, .16, .26, .40, .60, .72, 1], [0, 0, 26, 58, 16, 0, 0]))}
    def loose(t, k): return {**both('Fronts', 0, 0, 0, 0, 0), **both('Hinds', 0, 0, 0, 0, 0), **pair(lambda s, x: {s + 'Arm': (-34 + k * wave(2 * t, .2 * x), 0, -x * 24), s + 'Fore': (-20 + k * wave(2 * t, .4 + .1 * x), 0, -x * 10), s + 'Hand': (30, 0, 0), s + 'Thigh': (22 + k * wave(2 * t, .3 * x), x * 24, -x * 26), s + 'Shin': (-40 + k * wave(2 * t, .15 + .2 * x), 0, -x * 10), s + 'Foot': (40 + k * wave(2 * t, .6), 0, 0)})}
    def air(t): return {'Body@': (0, .60, 0), 'Bulk*': squash(1.04 + .06 * wave(2 * t)), 'Body': (14 * wave(t), 16 * wave(t, .25), 20 * wave(t, .1)), 'Head': (-12 + 8 * wave(2 * t), 0, 0), 'Throat*': (1.2, 1.3, 1.4), **loose(t, 24)}
    flat = {'Body': (8, 0, 172), 'Body@': (0, .66, .10), 'Bulk*': squash(.90), 'Head': (-16, 10, 0), 'Throat*': (1.1, 1.2, 1.3), **loose(.1, 8)}
    return [loop('Idle', 50, idle), loop('March', 26, hop),
        act('Attack', (0, idle(0)), (22, {'Body@': (0, -.13, -.10), 'Bulk*': squash(.66), 'Body': (2, 0, 0), 'Head': (-6, 0, 0), 'Throat*': (1.12, 1.1, 1.25), **both('Fronts', .12, 0, .08), **both('Hinds', .08, 0, .04)}), (24, {'Body@': (0, -.14, -.13), 'Bulk*': squash(.62), 'Head': (-3, 0, 0)}), (32, {'Body@': (0, .66, .42), 'Bulk*': squash(1.12), 'Body': (-13, 0, 0), 'Head': (-8, 0, 0), 'Throat*': (1, 1, 1), **both('Fronts', .06, .98, .78, -34), **both('Hinds', -.14, .54, -1.22, 128)}, 'out'),
            (40, {'Body@': (0, -.10, .30), 'Bulk*': squash(.70), 'Body': (5, 0, 0), 'Head': (9, 0, 0), 'Throat*': (1.3, 1.1, 1.2), **both('Fronts', .34, 0, .34), **both('Hinds', .30, 0, .02, 0)}, 'in'), (43, {'Body@': (0, -.16, .28), 'Bulk*': squash(.54), 'Body': (3, 0, 0), 'Head': (-4, 0, 0), 'Throat*': (1.16, 1, 1.1)}, 'out'), (48, {'Body@': (0, -.10, .24), 'Bulk*': squash(.84)}), (53, {'Body@': (0, -.10, .18), 'Bulk*': squash(.76)}), (64, idle(0)), marks=(22, 40, 64)),
        act('Stagger', (0, idle(0)), (4, {'Body@': (.05, -.04, -.14), 'Body': (-15, 8, 9), 'Head': (-14, 0, 8), 'Throat*': (1.2, 1.3, 1.5), 'LeftFronts': (0, .16, -.02, 20, 1)}, 'out'), (10, {'Body@': (0, -.08, -.04), 'Body': (5, 0, -2), 'Head': (5, 0, 0), 'Throat*': (1, 1, 1), 'LeftFronts': (0, 0, 0, 0, 1)}), (18, idle(0))),
        loop('Air', 18, air), act('Down', (0, flat), (2, {})), act('GetUp', (0, flat), (4, {'Bulk*': squash(.70), 'Body@': (0, .58, .10)}), (11, {'Body': (0, 0, 78), 'Body@': (0, 1.14, .04), 'Bulk*': squash(1.06), **pair(lambda s, x: {s + 'Arm': (-20, 0, x * 26), s + 'Thigh': (0, 0, x * 10)})}), (16, {**stand, 'Body': (4, 0, 0), 'Body@': (0, -.10, 0), 'Bulk*': squash(.70)}, 'in'), (22, idle(0)))]


# ---------------------------------------------------------------- ShadowWolf
def shadow_wolf():
    rig = Beast(dict(Root=(None, (0, 0, 0), (0, 0, .2)), Hips=('Root', (0, .80, -.44), (0, .80, -.10)), Chest=('Hips', (0, .80, -.10), (0, .82, .34)), Neck=('Chest', (0, .84, .36), (0, 1.00, .62)), Head=('Neck', (0, 1.00, .62), (0, .99, .90)), Jaw=('Head', (0, .965, .735), (0, .94, .97)), Tail=('Hips', (0, .84, -.58), (0, .72, -.84)), TailTip=('Tail', (0, .72, -.84), (0, .60, -1.10)), **pair(lambda s, x: {
        s + 'Arm': ('Chest', (x * .105, .70, .32), (x * .115, .45, .25)), s + 'Fore': (s + 'Arm', (x * .115, .45, .25), (x * .110, .09, .31)), s + 'Paw': (s + 'Fore', (x * .110, .09, .31), (x * .110, .03, .42)), s + 'Thigh': ('Hips', (x * .09, .74, -.42), (x * .125, .52, -.29)), s + 'Shin': (s + 'Thigh', (x * .125, .52, -.29), (x * .12, .30, -.56)), s + 'Hock': (s + 'Shin', (x * .12, .30, -.56), (x * .115, .04, -.47))})),
        {n: (s + a, s + b, s + c, (x * .11, 0, w)) for s, x in (('Left', -1), ('Right', 1)) for n, a, b, c, w in ((s + 'Fronts', 'Arm', 'Fore', 'Paw', .37), (s + 'Hinds', 'Thigh', 'Shin', 'Hock', -.45))})
    parts = [egg((0, .77, .24), (.145, .195, .28)), limb((0, .78, .12, .135), (0, .81, -.22, .098), (0, .80, -.44, .118)), egg((0, .80, -.44), (.13, .145, .18)), limb((0, .84, .38, .130), (0, .98, .62, .092)), egg((0, 1.03, .70), (.092, .086, .125)), limb((0, 1.005, .76, .064), (0, .985, .98, .036))]
    for x in (-1, 1): parts += [limb((x * .100, .74, .31, .082), (x * .115, .46, .255, .046), (x * .110, .10, .31, .029)), egg((x * .110, .044, .350), (.052, .043, .078)), limb((x * .085, .77, -.42, .112), (x * .125, .53, -.30, .066), (x * .12, .31, -.55, .033), (x * .115, .08, -.49, .028)), egg((x * .115, .042, -.440), (.049, .041, .074))]
    segs = dict(Hips=((0, .80, -.50), (0, .81, -.16), 2.0), Chest=((0, .80, -.02), (0, .78, .34), 2.4), Neck=((0, .88, .44), (0, .97, .58), 1.8), Head=((0, 1.02, .68), (0, .99, .98), 1.5), Arm=((.105, .64, .30), (.115, .47, .255), .9), Fore=((.115, .42, .26), (.110, .12, .31), .7), Paw=((.11, .05, .31), (.11, .03, .40), .7), Thigh=((.10, .68, -.40), (.125, .54, -.30), 1.15), Shin=((.125, .48, -.33), (.12, .33, -.53), .75), Hock=((.12, .27, -.55), (.115, .03, -.42), .65))
    def who(p):
        near = nearest(np.stack((abs(p[:, 0]), p[:, 1], p[:, 2]), 1), list(segs), segs); return np.where(np.isin(near, ['Hips', 'Chest', 'Neck', 'Head']), near, np.char.add(np.where(p[:, 0] < 0, 'Left', 'Right'), near))
    night, violet, dusk, haze, moon = srgb('16131d', .8), srgb('302940', .8), srgb('4d4363', .8), srgb('7b7092', .7), srgb('f6f3e6', 0)
    def paint(p, n):
        c = np.tile(np.array(violet[:3]), (len(p), 1)); c = lay(c, ease(.35, .9, n[:, 1]) * .85, night[:3]); c = lay(c, ease(-.1, -.8, n[:, 1]) * .55, dusk[:3]); c = lay(c, ease(.50, .68, grain(p, (16, 16, 5), 3)) * .55, dusk[:3]); c = lay(c, ease(.52, .30, p[:, 1]) * .8, night[:3]); return lay(c, ease(.88, .96, p[:, 2]) * .8, night[:3])
    body = sculpt(rig, merge(.035, *parts), (-.24, -.02, -.66), (.24, 1.16, 1.06), .013, 760, who, paint, .8, lambda p: .5 * (p[:, 2] > .66) + .3 * (p[:, 1] < .10)); skin = Skin(body); m = Kit(); r = random.Random(12)
    def coat(z, y, bone, n, l, w, lo=-90, hi=90, lean=(.42, -.18, -1), curl=-.16, off=0.0):
        """A ring of strokes round the body, thrown back, from lo to hi degrees over the back."""
        for k in range(n):
            a = math.radians(lo + (hi - lo) * (k + off) / max(1, n - 1)); look = V(math.sin(a), math.cos(a), 0); q, nn = skin.hit((0, y, z + r.uniform(-.03, .03)), look); top = look.y > .75; g = l * r.uniform(.8, 1.3); m.bone = bone; c0, c1 = (night, night) if top else (violet, haze) if (k * 3 + n) % 5 == 0 else (violet, dusk) if k % 2 else (night, violet)
            m.tuft(q - nn * .015, (look.x * lean[0] + r.uniform(-.1, .1), look.y * lean[0] + lean[1] * (1 - abs(look.y)) + r.uniform(-.08, .08), lean[2]), g, w * r.uniform(.85, 1.2), .026, c0, c1, (0, (.20 if top else curl) * g, 0), tuple(nn), .95)
    coat(.40, .84, 'Chest', 9, .30, .100, -165, 165, off=.0); coat(.26, .80, 'Chest', 8, .30, .100, -150, 150); coat(.08, .80, 'Chest', 7, .28, .092, -140, 140); coat(-.10, .81, 'Hips', 6, .25, .080, -120, 120); coat(-.28, .81, 'Hips', 6, .24, .080, -115, 115); coat(-.44, .81, 'Hips', 7, .24, .080, -125, 125)
    coat(.66, 1.00, 'Neck', 10, .24, .086, -165, 165, (.62, -.10, -1)); coat(.54, .95, 'Neck', 9, .27, .094, -170, 170, (.55, -.15, -1))
    for k in range(9): z = .56 - k * .125; q, _ = skin.hit((0, .8, z), (0, 1, 0)); m.bone = 'Neck' if k < 2 else 'Chest' if k < 6 else 'Hips'; m.tuft(q + V((k % 2 - .5) * .030, -.02, 0), ((k % 2 - .5) * .3, .72, -1), .25 + .05 * (k % 3), .078, .034, night, night if k % 3 else dusk, (0, .02, -.06), (1, .2, 0), .9)      # hackles
    for k, (x, y, l) in enumerate(((0, .91, .27), (-.055, .88, .25), (.055, .88, .25), (-.10, .82, .24), (.10, .82, .24), (0, .80, .26), (-.05, .73, .22), (.05, .73, .22))): m.bone = 'Neck' if y > .9 else 'Chest'; q, n = skin.at((x, y, .56 if y > .9 else .54)); m.tuft(q - n * .02, (x * 1.6, -1, .30), l, .092, .028, violet if k % 3 else night, haze if k % 4 == 0 else dusk, (0, -.02, -.05), tuple(n), .95)      # a ragged bib
    for s, x in (('Left', -1), ('Right', 1)):
        m.bone = s + 'Arm'; m.tuft((x * .115, .64, .36), (x * .10, -1, .10), .24, .085, .024, violet, night, (0, 0, -.04), (x * .4, 0, 1)); m.bone = s + 'Fore'; m.tuft((x * .115, .22, .285), (0, -.9, -.5), .12, .034, .014, night, violet, (0, 0, 0), (x, 0, 0))
        m.bone = s + 'Arm'; m.tuft((x * .125, .62, .27), (x * .08, -.75, -.65), .22, .070, .022, violet, dusk, (0, 0, -.05), (x, 0, .1)); m.tuft((x * .120, .50, .22), (x * .05, -.8, -.6), .17, .050, .018, night, violet, (0, 0, -.03), (x, 0, 0))
        m.bone = s + 'Thigh'; m.tuft((x * .165, .74, -.36), (x * .02, -1, -.25), .30, .110, .022, violet, night, (0, 0, -.08), (x, 0, .1)); m.tuft((x * .145, .66, -.46), (x * .06, -.8, -.6), .26, .085, .022, night, dusk, (0, 0, -.05), (x, 0, 0)); m.bone = s + 'Shin'; m.tuft((x * .125, .42, -.46), (0, -.55, -.85), .15, .046, .016, night, violet, (0, 0, 0), (x, 0, 0)); m.bone = s + 'Fore'; m.tuft((x * .115, .30, .265), (0, -.8, -.6), .13, .036, .014, night, violet, (0, 0, 0), (x, 0, 0))
        m.bone = 'Head'; e = V(x * .056, 1.085, .665); m.tuft(e, (x * .34, 1, -.30), .215, .092, .034, night, night, (x * .01, .01, -.04), (x * .3, .3, 1), .72); m.tuft(e + V(x * .004, .012, .014), (x * .34, 1, -.30), .150, .052, .022, dusk[:3] + (0,), violet[:3] + (0,), (x * .01, .01, -.03), (x * .3, .3, 1), .72)
        for k, (y, l) in enumerate(((1.02, .17), (.985, .19), (.955, .15))): m.tuft((x * .078, y, .745 - .02 * k), (x * .55, -.15 - .22 * k, -1), l, .062, .020, violet, dusk if k == 1 else night, (0, -.02, 0), (x, 0, .3))
        look = V(x * .72, .30, .62).normalized(); q, n = skin.hit((x * .058, 1.030, .790), look); n = (n + look).normalized(); slant = (x * .75, 1, -.25); m.dome(q - n * .006, n, (.056, .030), .014, [srgb('08060c', 0)] * 2, 9, slant); m.dome(q + n * .003, n, (.043, .017), .015, [moon] * 3, 8, slant)
        m.tuft(q + V(-x * .012, .026, .034), (x * .42, .42, -1), .150, .040, .024, night, night, (0, .02, 0), (x * .5, 1, 0), 1.0, .5)      # an angry brow
        for z, l in ((.955, .046), (.905, .024), (.865, .024)): m.tuft((x * (.022 + (.955 - z) * .22), .962, z), (x * .05, -1, -.1), l, .016, .016, srgb('efe9d6', .2), srgb('fffdf4', .2), (0, 0, 0), (0, 0, 1), .75)
    m.bone = 'Head'; m.ball((0, 1.000, 1.008), (.024, .019, .020), srgb('0c0911', .5), 'Head', 6, 3)
    q, n = skin.hit((0, 1.082, .750), (0, .80, .60)); up = n.cross(V(1, 0, 0)); up = up if up.y > 0 else -up; c = [skin.hit(q + V(math.sin(t) * .027, 0, 0) - up * (math.cos(t) * .030 - .012), n) for t in np.linspace(-2.05, 2.05, 9)]; m.band([k + o * .007 for k, o in c], up, [.002, .007, .012, .015, .017, .015, .012, .007, .002], .006, moon, moon)      # the moon it swallowed a piece of
    # jaw with a dark mouth inside
    m.bone = 'Jaw'; m.tube([((0, .950, .735), .050, .024, None, violet), ((0, .940, .82), .040, .020, None, violet), ((0, .940, .91), .027, .015, None, night), ((0, .945, .965), .012, .009, None, night)], violet, 'Jaw', 7); m.band([(0, .966, .75), (0, .960, .85), (0, .956, .935)], (1, 0, 0), [.058, .046, .020], .008, srgb('5d3447', 0), srgb('8b5563', 0))
    for x in (-1, 1): m.tuft((x * .017, .950, .940), (0, 1, .05), .038, .014, .014, srgb('efe9d6', .2), srgb('fffdf4', .2), (0, 0, 0), (0, 0, 1), .75); m.tuft((x * .034, .940, .80), (x * .25, -.6, -1), .13, .044, .016, violet, dusk, (0, -.02, 0), (x, -.4, 0))
    # tail: a brush running dry
    for k in range(17):
        u = k / 16; q = V(0, .84, -.58).lerp(V(0, .62, -1.02), u); m.bone = 'Tail' if u < .5 else 'TailTip'; a = k * 2.4; o = V(math.cos(a), math.sin(a) * .8, 0); w = .055 * math.sin(math.pi * min(1, u * .8 + .25)); dry = u > .62; m.tuft(q + o * w * .5, (o.x * .22, -.42 + o.y * .24, -1), (.24, .30)[k % 2] * (1.18 if dry else 1), .036 if dry else .074, .022 if dry else .030, violet if k % 3 else night, haze if dry or k % 4 == 0 else dusk, (o.x * .03, -.03 + .05 * u, 0), (o.x, o.y + .1, 0), .9)
    return rig, finish('ShadowWolf', [body, m.build('Bits', rig)], .66, .16), wolf_clips()


def wolf_clips():
    feet = {s + n: (0, 0, 0, 0, 1) for s in ('Left', 'Right') for n in ('Fronts', 'Hinds')}; stand = {**feet, **{b: (0, 0, 0) for b in ('Hips', 'Hips@', 'Chest', 'Neck', 'Head', 'Jaw', 'Tail', 'TailTip')}}
    def both(n, x, y, z, pitch=0, hold=1): return {'Left' + n: (-x, y, z, pitch, hold), 'Right' + n: (x, y, z, pitch, hold)}
    def step(p, front, back, lift, duty, tip=36.0, toe=-14.0):
        p %= 1
        if p < duty: return (0, 0, front + (back - front) * p / duty, 0, 1)
        u = (p - duty) / (1 - duty); return (0, lift * math.sin(math.pi * u) ** .8, back + (front - back) * float(ease(0, 1, u)), float(np.interp(u, [0, .3, .75, 1], [0, tip, toe, 0])), 1)
    def idle(t): return {**stand, 'Hips@': (0, -.012 + .008 * wave(t), 0), 'Chest': (1.2 * wave(t, .1), 0, 0), 'Neck': (6 + 2 * wave(t, .2), 5 * wave(t, .3), 0), 'Head': (-3 - 2 * wave(t, .1), 7 * wave(t, .25), 3 * wave(t)), 'Jaw': (4 + 3 * wave(2 * t), 0, 0), 'Tail': (2 * wave(t, .1), 9 * wave(t), 0), 'TailTip': (-6 + 4 * wave(t), 14 * wave(t, -.15), 0)}
    def gallop(t):
        b = wave(t, .02)      # +1 gathered under itself, -1 stretched out
        return {'Hips@': (0, .02 + .06 * wave(t, -.32), .02 * b), 'Hips': (-15 * b - 2, 0, 0), 'Chest': (27 * b + 2, 0, 0), 'Neck': (-9 * b + 14, 0, 0), 'Head': (-6 * b - 16, 0, 0), 'Jaw': (12 + 5 * wave(t, .3), 0, 0), 'Tail': (-24 + 16 * wave(t, -.1), 0, 4 * wave(t)), 'TailTip': (-14 + 22 * wave(t, -.28), 0, 6 * wave(t, -.1)),
            'LeftHinds': step(t - .10, .52, -.34, .20, .36, 62, -20), 'RightHinds': step(t - .20, .50, -.36, .20, .36, 62, -20), 'LeftFronts': step(t - .60, .34, -.42, .24, .34, 70, -26), 'RightFronts': step(t - .48, .36, -.40, .24, .34, 70, -26)}
    def prowl(t): return {'Hips@': (.012 * wave(t), -.115 + .012 * wave(2 * t), 0), 'Hips': (3, 0, 3 * wave(t)), 'Chest': (5, 5 * wave(t, .25), -4 * wave(t, .1)), 'Neck': (32 + 3 * wave(2 * t), 0, 0), 'Head': (-28 - 2 * wave(2 * t), 6 * wave(t, .4), 0), 'Jaw': (9 + 4 * wave(2 * t, .2), 0, 0), 'Tail': (12, 7 * wave(t, .1), 0), 'TailTip': (-8, 12 * wave(t, -.1), 0),
        'LeftHinds': step(t, .17, -.17, .09, .66, 26, -8), 'LeftFronts': step(t - .25, .17, -.17, .11, .66, 34, -8), 'RightHinds': step(t - .5, .17, -.17, .09, .66, 26, -8), 'RightFronts': step(t - .75, .17, -.17, .11, .66, 34, -8)}
    def loose(t, k): return {**both('Fronts', 0, 0, 0, 0, 0), **both('Hinds', 0, 0, 0, 0, 0), **pair(lambda s, x: {s + 'Arm': (-24 + k * wave(2 * t, .25 * x), 0, -x * 5), s + 'Fore': (24 + k * .7 * wave(2 * t, .1 + .25 * x), 0, 0), s + 'Paw': (36, 0, 0), s + 'Thigh': (10 + k * wave(2 * t, .4 + .25 * x), 0, -x * 5), s + 'Shin': (12 + k * .6 * wave(2 * t, .2 + .25 * x), 0, 0), s + 'Hock': (18, 0, 0)})}
    def air(t): return {'Hips@': (0, .16, 0), 'Hips': (18 * wave(t), 14 * wave(t, .25), 26 * wave(t, .1)), 'Chest': (-14 + 16 * wave(2 * t), 10 * wave(t), 0), 'Neck': (-18, 16 * wave(t, .2), 0), 'Head': (-14, 0, 0), 'Jaw': (26, 0, 0), 'Tail': (30 * wave(2 * t), 24 * wave(t), 0), 'TailTip': (30 * wave(2 * t, -.15), 24 * wave(t, -.15), 0), **loose(t, 34)}
    flat = {**stand, 'Hips': (0, 0, 86), 'Hips@': (-.10, -.60, 0), 'Chest': (4, 0, 2), 'Neck': (10, 0, 4), 'Head': (6, 0, 4), 'Jaw': (14, 0, 0), 'Tail': (4, 0, 0), 'TailTip': (6, 0, 0), **loose(.1, 8)}
    crouch = {'Hips@': (0, -.17, -.14), 'Hips': (-3, 0, 0), 'Chest': (9, 0, 0), 'Neck': (16, 0, 0), 'Head': (-26, 0, 0), 'Jaw': (17, 0, 0), 'Tail': (-26, 0, 0), 'TailTip': (-20, 0, 0), **both('Fronts', .035, 0, .10), **both('Hinds', .025, 0, .03)}
    return [loop('Idle', 44, idle), loop('March', 14, gallop),
        act('Attack', (0, idle(0)), (13, crouch), (16, {'Hips@': (.012, -.175, -.15), 'Head': (-28, 0, 4), 'Jaw': (21, 0, 0)}), (18, {'Hips@': (-.012, -.18, -.16), 'Head': (-28, 0, -4)}), (24, {'Hips@': (0, .28, .30), 'Hips': (-10, 0, 0), 'Chest': (-8, 0, 0), 'Neck': (16, 0, 0), 'Head': (-8, 0, 0), 'Jaw': (48, 0, 0), 'Tail': (24, 0, 0), 'TailTip': (14, 0, 0), **both('Fronts', .02, .90, .74, -52), **both('Hinds', 0, .36, -.42, 74)}, 'out'),
            (30, {'Hips@': (0, .16, .44), 'Hips': (12, 0, 0), 'Chest': (6, 0, 0), 'Neck': (6, 0, 0), 'Head': (-4, 0, 0), 'Jaw': (6, 0, 0), 'Tail': (-20, 0, 0), 'TailTip': (-26, 0, 0), **both('Fronts', .03, .04, .62, -10), **both('Hinds', 0, .30, .10, 50)}, 'in'), (34, {'Hips@': (0, -.10, .36), 'Hips': (4, 0, 0), 'Chest': (10, 0, 0), 'Neck': (12, 0, 0), 'Head': (-18, 0, 0), **both('Fronts', .04, 0, .46), **both('Hinds', .02, 0, .40)}, 'out'), (46, idle(0)), marks=(18, 24, 46)),
        act('Stagger', (0, idle(0)), (4, {'Hips@': (.04, -.06, -.13), 'Hips': (-6, 0, 7), 'Chest': (-10, 12, 7), 'Neck': (-22, 20, 0), 'Head': (-12, 12, 10), 'Jaw': (30, 0, 0), 'Tail': (30, 0, 0), 'LeftFronts': (-.03, .14, .05, 40, 1)}, 'out'), (10, {'Hips@': (0, -.04, -.05), 'Hips': (0, 0, 0), 'Chest': (6, 0, 0), 'Neck': (16, 0, 0), 'Head': (0, 0, 0), 'Jaw': (8, 0, 0), 'Tail': (6, 0, 0), 'LeftFronts': (0, 0, 0, 0, 1)}), (18, idle(0))),
        loop('Air', 16, air), act('Down', (0, flat), (2, {})), act('GetUp', (0, flat), (7, {'Hips': (0, 0, 40), 'Hips@': (-.04, -.18, 0), 'Neck': (-14, 0, -10), **pair(lambda s, x: {s + 'Arm': (-50, 0, 0), s + 'Fore': (70, 0, 0), s + 'Thigh': (-30, 0, 0), s + 'Shin': (60, 0, 0)})}), (14, {**crouch, 'Jaw': (4, 0, 0), **{s + b: (0, 0, 0) for s in ('Left', 'Right') for b in ('Arm', 'Fore', 'Paw', 'Thigh', 'Shin', 'Hock')}}), (20, idle(0))),
        loop('Prowl', 40, prowl)]


# ---------------------------------------------------------------- pictures: flat light and a brush outline, close to the game's own shader
def stage(obs):
    def flat(name):
        m = bpy.data.materials.new(name); m.use_nodes = True; m.use_backface_culling = True; t = m.node_tree; t.nodes.clear(); e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], o.inputs[0]); return m, t, e
    ink, t, e = flat('Line'); e.inputs[0].default_value = (.012, .010, .016, 1); cel, t, e = flat('Cel'); col = t.nodes.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; geo = t.nodes.new('ShaderNodeNewGeometry'); dot = t.nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = B((-.42, .74, .52)); t.links.new(geo.outputs['Normal'], dot.inputs[0])
    ramp = t.nodes.new('ShaderNodeValToRGB'); r = ramp.color_ramp; r.elements[0].position = .47; r.elements[0].color = (.44, .41, .52, 1); r.elements[1].position = .52; r.elements[1].color = (1, 1, 1, 1); k = t.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = k.inputs[2].default_value = .5; t.links.new(dot.outputs['Value'], k.inputs[0]); t.links.new(k.outputs[0], ramp.inputs[0])
    mul = t.nodes.new('ShaderNodeVectorMath'); mul.operation = 'MULTIPLY'; t.links.new(col.outputs[0], mul.inputs[0]); t.links.new(ramp.outputs[0], mul.inputs[1]); t.links.new(mul.outputs[0], e.inputs[0])
    for ob in obs:
        me = ob.data; a = np.empty(len(me.loops) * 4, 'f4'); me.color_attributes[0].data.foreach_get('color_srgb', a); me.color_attributes[0].name = 'Col'; vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi); w = np.zeros(len(me.vertices)); w[vi] = a.reshape(-1, 4)[:, 3]; g = ob.vertex_groups.new(name='Line')
        for x in np.unique(w): g.add(np.nonzero(w == x)[0].tolist(), float(x), 'REPLACE')
        me.materials.clear(); me.materials.append(cel); me.materials.append(ink); s = ob.modifiers.new('Line', 'SOLIDIFY'); s.thickness, s.offset, s.use_rim, s.use_flip_normals, s.material_offset, s.vertex_group = .011, 1, False, True, 1, 'Line'
    bpy.ops.mesh.primitive_plane_add(size=60); g, t, e = flat('Ground'); e.inputs[0].default_value = (.76, .67, .50, 1); bpy.context.object.data.materials.append(g)
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 8; sc.world = bpy.data.worlds.new('W'); sc.world.use_nodes = True; next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.80, .72, .56, 1); sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'PNG'


def film(path, shots, target, dist, size=(220, 220), cols=10, lens=50):
    """shots: [(frame, yaw, pitch)]. Writes one contact sheet."""
    import subprocess, tempfile
    sc = bpy.context.scene; cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = lens; sc.render.resolution_x, sc.render.resolution_y = size; tmp = tempfile.mkdtemp()
    for i, (f, yaw, pitch) in enumerate(shots):
        if f is not None: sc.frame_set(f)
        cam.location = B(target) - aim(yaw, -pitch) * dist; cam.rotation_euler = (B(target) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = f'{tmp}/{i:03d}.png'; bpy.ops.render.render(write_still=True)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f'{tmp}/%03d.png', '-vf', f'tile={min(cols, len(shots))}x{math.ceil(len(shots) / cols)}:color=white', '-frames:v', '1', path]); print('PREVIEW', path)


def ground(ob, table):
    """The lowest point in every clip, to catch feet that sink."""
    out = []
    for c in table:
        low = 9
        for f in range(c['start'], c['end'] + 1, 2): bpy.context.scene.frame_set(f); e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); a = np.empty(len(e.vertices) * 3, 'f4'); e.vertices.foreach_get('co', a); low = min(low, a[2::3].min())
        out.append(f"{c['name']} {low:+.2f}")
    print('LOWEST', ob.name, ', '.join(out))


# ---------------------------------------------------------------- build
KINDS = dict(Blot=(blot, (0, .36, .05), 1.7), Drummer=(drummer, (0, 1.15, .1), 5.4), Kappa=(kappa, (0, .62, 0), 3.1), Toad=(toad, (0, .80, .05), 5.6), ShadowWolf=(shadow_wolf, (0, .62, 0), 4.0), Chochin=(chochin, (0, 1.05, 0), 3.1))
argv = sys.argv[sys.argv.index('--') + 1:]
def opt(n): return argv[argv.index(n) + 1] if n in argv else None


if opt('--kind'):
    kind = opt('--kind'); make, target, dist = KINDS[kind]; reset(); rig, ob, clips = make(); table = rig.animate(clips); assert len(rig.bones) <= 20 and all(len(v.groups) == 1 for v in ob.data.vertices)
    export(kind, [rig.ob, ob], table); print('EXPORTED tris', kind, sum(len(p.vertices) - 2 for p in ob.data.polygons), 'bones', len(rig.bones), [(c['name'], c['start'], c['end'], c['marks']) for c in table])
    if opt('--preview'):
        out = opt('--preview'); ground(ob, table); stage([ob]); at = {c['name']: c for c in table}; film(f'{out}/{kind}_big.png', [(0, 180, 6), (0, 215, 14), (0, 270, 6), (0, 20, 14)], target, dist * .8, (480, 480), 4)
        shots = [(c['start'] + round((c['end'] - c['start']) * k / 5), y, 10) for c in table for y in (212, 270) for k in range(5)]; film(f'{out}/{kind}.png', shots, target, dist, (230, 230), 10)
