"""The deer of the prologue: one soft body grown from capsules, skinned to a small rig that the game poses by itself. Shoulder height 1.0; the shell is drawn larger.
uv: where a point sits on the resting body (side view), so that paint stays on it. `blender -b -P deer.py -- [--preview folder] [--ink picture.png]`"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
import numpy as np, bmesh
reset()
INK, INK2, PALE = srgb('2b2732'), srgb('46414e'), srgb('8b8792')
# joints in character space (x right, y up, z forward)
J = dict(hip=(0, .97, -.40), waist=(0, .95, -.10), chest=(0, .93, .24), withers=(0, 1.02, .30), neck=(0, 1.10, .42), throat=(0, 1.36, .58), skull=(0, 1.52, .66), nose=(0, 1.44, .90))
F_, H_ = .115, .125      # half widths of the front and hind legs
def leg(x, front):
    return [(x, .86, .27), (x * 1.08, .60, .30), (x * 1.02, .34, .285), (x, .09, .30), (x, .0, .345)] if front else [(x * .9, .88, -.40), (x * 1.10, .62, -.32), (x * 1.0, .40, -.50), (x, .10, -.455), (x, .0, -.41)]
BONES = {'Root': (None, (0, 0, 0), (0, 0, .2)), 'Hips': ('Root', J['waist'], J['hip']), 'Chest': ('Root', J['waist'], J['chest']), 'Neck': ('Chest', J['neck'], J['throat']), 'Head': ('Neck', J['skull'], J['nose']), 'Tail': ('Hips', (0, 1.02, -.56), (0, .90, -.68))}
for s, x in (('L', -1), ('R', 1)):
    BONES['Ear' + s] = ('Head', (x * .055, 1.575, .625), (x * .26, 1.73, .53))
    for part, w, front in (('F', F_, True), ('H', H_, False)):
        p = leg(x * w, front); up = 'Chest' if front else 'Hips'
        for k, n in enumerate(('Up', 'Low', 'Foot')): BONES[part + s + n] = (up if k == 0 else part + s + ('Up', 'Low')[k - 1], p[k + (0 if k < 2 else 0)], p[k + 1] if k < 2 else p[4])


class Small(Rig):
    def __init__(self): self.s = 1; self.bones = BONES; self.ob = build_armature(BONES); self.rest = {b.name: b.matrix_local.copy() for b in self.ob.data.bones}


def capsule(m, a, b, ra, rb, col=INK, n=12):
    a, b = Vector(a), Vector(b); m.tube([(a, ra, ra), (b, rb, rb)], col, 'x', n); m.ball(tuple(a), ra, col, 'x', n, 8); m.ball(tuple(b), rb, col, 'x', n, 8)


m = Mesh(); S = lambda a, b, ra, rb: capsule(m, a, b, ra, rb)
S((0, .96, -.40), (0, .955, -.12), .178, .148); S((0, .955, -.12), (0, .93, .20), .148, .186); S((0, .93, .20), (0, .99, .34), .19, .14); S((0, .97, -.42), (0, .93, -.47), .17, .15)
S((0, 1.0, .33), (0, 1.22, .50), .125, .085); S((0, 1.22, .50), (0, 1.46, .62), .085, .072); S((0, 1.525, .635), (0, 1.505, .715), .100, .088); S((0, 1.495, .735), (0, 1.455, .855), .068, .047); S((0, 1.45, .86), (0, 1.445, .885), .046, .040)
S((0, 1.02, -.54), (0, .91, -.67), .045, .022)
for x in (-1, 1):
    S((x * .065, 1.585, .615), (x * .150, 1.665, .575), .024, .050); S((x * .150, 1.665, .575), (x * .265, 1.735, .53), .050, .012)
    S((x * .038, 1.60, .645), (x * .066, 1.70, .63), .016, .013); S((x * .066, 1.70, .63), (x * .055, 1.79, .66), .013, .008); S((x * .066, 1.70, .63), (x * .10, 1.755, .675), .010, .007)
    for w, front in ((F_, True), (H_, False)):
        p = leg(x * w, front); r = (.095, .050, .034, .026, .032) if front else (.125, .068, .036, .027, .033)
        for k in range(4): S(p[k], p[k + 1], r[k], r[k + 1])
raw = m.build('Deer'); raw.data.remesh_voxel_size = .0125; raw.data.remesh_voxel_adaptivity = 0
bpy.context.view_layer.objects.active = raw; raw.select_set(True); bpy.ops.object.voxel_remesh(); s = raw.modifiers.new('S', 'SMOOTH'); s.factor = .5; s.iterations = 9; bpy.ops.object.modifier_apply(modifier='S')
d = raw.modifiers.new('D', 'DECIMATE'); d.ratio = min(1, 5200 / max(1, sum(len(p.vertices) - 2 for p in raw.data.polygons))); bpy.ops.object.modifier_apply(modifier='D'); me = raw.data
n = len(me.vertices); p = np.empty(n * 3, 'f4'); me.vertices.foreach_get('co', p); p = p.reshape(-1, 3); c = np.stack((-p[:, 0], p[:, 2], -p[:, 1]), 1)      # back to character space
rig = Small(); names = [b for b in BONES if b != 'Root']


def seg(a, b): a, b = np.array(a), np.array(b); d = b - a; u = np.clip(((c - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(c - a - u[:, None] * d, axis=1)


dist = np.stack([seg(BONES[b][1], BONES[b][2]) for b in names], 1); side = c[:, 0]
for i, b in enumerate(names):      # legs only take what is on their side and below the belly, ears only the head
    if b[0] in 'FH' and b not in ('Hips', 'Head'): dist[:, i] += np.where(side * (-1 if b[1] == 'L' else 1) < 0, 9, 0) + np.where(c[:, 1] > .92, 9, 0) + np.where((c[:, 2] > 0) != (b[0] == 'F'), 9, 0)
    elif b.startswith('Ear'): dist[:, i] += np.where(side * (-1 if b == 'EarL' else 1) < .05, 9, 0) + np.where(c[:, 1] < 1.56, 9, 0) + np.where(c[:, 2] > .64, 9, 0)
    elif b in ('Hips', 'Chest'): dist[:, i] = np.maximum(0, dist[:, i] - .10) + np.where(c[:, 1] < .74, (0.74 - c[:, 1]) * 3, 0)
    elif b == 'Tail': dist[:, i] += np.where(c[:, 2] > -.56, 9, 0)
w = np.exp(-(dist / .035) ** 1.0 + (dist.min(1, keepdims=True) / .035)); w[w < .03] = 0; w /= w.sum(1, keepdims=True)
e = np.empty(len(me.edges) * 2, 'i4'); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
for _ in range(6): s = w.copy(); k = np.ones(n); np.add.at(s, e[:, 0], w[e[:, 1]]); np.add.at(s, e[:, 1], w[e[:, 0]]); np.add.at(k, e[:, 0], 1); np.add.at(k, e[:, 1], 1); w = s / k[:, None]
keep = np.argsort(-w, 1)[:, :4]
for i, b in enumerate(names): raw.vertex_groups.new(name=b)
for v in range(n):
    t = w[v, keep[v]].sum()
    for i in keep[v]:
        if w[v, i] > .01: raw.vertex_groups[names[i]].add([v], float(w[v, i] / t), 'REPLACE')
raw.parent = rig.ob; a = raw.modifiers.new('Rig', 'ARMATURE'); a.object = rig.ob
for x in list(me.color_attributes): me.color_attributes.remove(x)
col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); uv = me.uv_layers.new(name='UV'); belly = np.clip((.90 - c[:, 1]) / .12, 0, 1) * (c[:, 1] > .72); pale = np.clip(belly * .55 + (np.linalg.norm(c - np.array((0, 1.43, .93)), axis=1) < .05) * .3, 0, 1)
for l in me.loops:
    v = l.vertex_index; q = pale[v]; col.data[l.index].color_srgb = tuple(INK2[j] + (PALE[j] - INK2[j]) * q for j in range(3)) + (.62,); uv.data[l.index].uv = (float(c[v, 2] + .75) / 1.75, float(c[v, 1]) / 1.8)
me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); print('DEER verts', n, 'faces', len(me.polygons))
for f in (0, 5):
    for b in rig.ob.pose.bones: b.rotation_mode = 'QUATERNION'; b.keyframe_insert('rotation_quaternion', frame=f); b.keyframe_insert('location', frame=f)
export('Deer', [rig.ob, raw], [dict(name='Idle', start=0, end=5, loop=True, marks=[])])
if '--preview' in sys.argv: preview(sys.argv[sys.argv.index('--preview') + 1] + '/deer.png', [0], (0, .9, .1), 4.6, 235, 8, 700, 1)
if '--ink' in sys.argv:      # a brushed picture of it for the last painting, on white like every picture in Share/Art/Painting. A real painting may replace it
    out = sys.argv[sys.argv.index('--ink') + 1]; from mathutils import Matrix; R = 1600; sc = bpy.context.scene; sc.frame_set(0); rig.ob.animation_data_clear()
    def turn(b, deg, axis): pb = rig.ob.pose.bones[b]; q = pb.matrix.copy(); t = Matrix.Translation(q.to_translation()); pb.matrix = t @ Matrix.Rotation(math.radians(deg), 4, axis) @ t.inverted() @ q; bpy.context.view_layer.update()
    for b, deg, axis in (('Neck', 10, 'X'), ('Head', -4, 'X'), ('Head', 24, 'Z'), ('FLUp', -38, 'X'), ('FLLow', 72, 'X'), ('FLFoot', 34, 'X'), ('FRUp', -5, 'X'), ('HLUp', -13, 'X'), ('HRUp', 9, 'X')): turn(b, deg, axis)
    for l in me.loops: v = l.vertex_index; col.data[l.index].color_srgb = (float(c[v, 2] + .75) / 1.75, float(c[v, 1]) / 1.8, 1, 1)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.25; d_ = -aim(292, 6); at = B((0, .90, .12)); cam.location = at + d_ * 6; cam.rotation_euler = (at - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sc.render.resolution_x = sc.render.resolution_y = R; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sh.show_object_outline = sh.show_cavity = sh.show_shadows = False; pix = []
    for light, kind in (('FLAT', 'VERTEX'), ('STUDIO', 'SINGLE')):
        sh.light = light; sh.color_type = kind; sh.single_color = (.8, .8, .8); f = out + '.pass.png'; sc.render.filepath = f; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; q = np.empty(R * R * 4, 'f4'); im.pixels.foreach_get(q); pix.append(q.reshape(R, R, 4)); bpy.data.images.remove(im); os.remove(f)
    A = pix[0][..., 3]; U, V = pix[0][..., 0], pix[0][..., 1]; L = pix[1][..., 0]; rnd = np.random.default_rng(7); yy, xx = np.mgrid[0:R, 0:R].astype('f4')
    def blur(a, r):
        for ax in (0, 1):
            for _ in range(2): k = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in (0, 1)], mode='edge'), axis=ax); a = (np.take(k, range(2 * r + 1, 2 * r + 1 + R), ax) - np.take(k, range(0, R), ax)) / (2 * r + 1)
        return a
    def noise(sx, sy, x=xx, y=yy):
        g = rnd.random((R // 4 + 8, R // 4 + 8)).astype('f4'); u, v = np.abs(x) / sx, np.abs(y) / sy; i, j = u.astype(int), v.astype(int); fu, fv = u - i, v - j; fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv); n = R // 4 + 7; i %= n; j %= n; return (g[j, i] * (1 - fu) + g[j, i + 1] * fu) * (1 - fv) + (g[j + 1, i] * (1 - fu) + g[j + 1, i + 1] * fu) * fv
    ragged = (blur(A, 3) + (noise(9, 9) - .5) * .5 + (noise(60, 5) - .5) * .30 > .5) * 1.0; ragged = blur(ragged, 1); inside = blur(A, 13); wide = blur(A, 46); wob = noise(110, 110); under = np.clip(np.gradient(blur(A, 6), axis=0) * 24, -1, 1); step = lambda a, b, t: np.clip((t - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((t - a) / (b - a), 0, 1))
    line = step(.12, -.04, inside - (.50 + .22 * wob + .20 * under)) * step(.10, .34, noise(70, 70) + .30 * under + .12); wash = np.clip((.66 - blur(L, 5)) * 1.9 + (noise(120, 120) - .5) * .9 + (noise(40, 40) - .5) * .35 + step(.80, .45, wide) * .30 + step(.45, .10, V) * .30, 0, 1) * .80; wash = np.maximum(wash, step(.02, -.02, np.abs(wash - .32) - .012) * .5)
    back = step(.50, .55, V + (noise(80, 30) - .5) * .13 + (noise(16, 16) - .5) * .04) * step(.10, .26, noise(70, 16, xx + yy * .5, yy - xx * .12)) * step(.79, .72, U); sock = step(.19, .13, V + (noise(20, 40) - .5) * .06) * step(.05, .06, V); red = np.maximum(back, sock) * (.72 + .28 * noise(40, 40)); sp = np.zeros_like(U)
    for k in range(26): u0, v0 = .16 + .46 * rnd.random(), .505 + .085 * rnd.random(); sp = np.maximum(sp, step(1, .75, np.hypot((U - u0) / .0105, (V - v0) / .0085) + (noise(8, 8) - .5) * .5))
    red *= 1 - sp; black = np.maximum(step(.052, .044, V), step(.945, .955, V + (noise(12, 12) - .5) * .02)); black = np.maximum(black, step(.925, .935, U) * step(.70, .72, V)); black = np.maximum(black, step(1, .8, np.hypot((U - .826) / .0095, (V - .855) / .0085)))
    k = np.clip(np.maximum(np.maximum(line, black), wash * (1 - red * .97)), 0, 1) * ragged; red = red * ragged * (1 - k * .55)
    for _ in range(24):      # drops around it
        a, r0 = rnd.random() * 6.28, rnd.uniform(520, 700); r = rnd.uniform(2, 9) * (1 if rnd.random() < .8 else 1.8); e = step(1, .8, np.hypot(xx - R / 2 - math.cos(a) * r0, (yy - R * .50 - math.sin(a) * r0 * .72)) / r + (noise(7, 7) - .5) * .8);
        if rnd.random() < .45: k = np.maximum(k, e * .95)
        else: red = np.maximum(red, e * .9)
    rgb = np.ones((R, R, 3), 'f4'); rgb = rgb * (1 - red[..., None]) + np.array((.86, .10, .09)) * red[..., None]; rgb = rgb * (1 - k[..., None]) + np.array((.07, .065, .07)) * k[..., None]; rgb[(A < .02) & (k < .02) & (red < .02)] = 1
    im = bpy.data.images.new('Ink', R, R); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.concatenate((rgb, np.ones((R, R, 1), 'f4')), 2).astype('f4').ravel()); im.filepath_raw = out; im.file_format = 'PNG'; im.save(); print('INK', out)
