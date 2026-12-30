"""The River Serpent's head from the user's Tripo model: 52 pieces without any colour. The face takes its paint from the pictures the model was made from, everything else from what the piece is."""
import bpy, math, os
import numpy as np
import tripo
from bloomrig import srgb

HOME = f'{tripo.SHARE}/New/SerpentHead'; SIZE = 6.5
HINGE = np.array((0, .335, .075)); SHUT = 33      # the corner of the mouth, and how far the model's jaw hangs open
JADE, BONE, TONGUE, JAW = (5, 6), (28, 41, 42, 43, 44, 45, 47, 50), (35,), (4, 28, 35, 40, 43, 50, 19)
FACE = (4, 15, 18, 20, 23, 25, 30, 34, 36, 37, 38, 39, 46, 49)
rgb = lambda h: np.array(srgb(h)[:3])
WHITE, GROOVE, SCALE, SCALE2, LEAF, LEAF2, TOOTH, RED, DARK = map(rgb, ('f7f6fb', '4f69b4', 'a9cdea', '6f9fd0', '6fb58c', '3c7d5e', 'f3ead2', 'c8424c', '6b1f30'))
parts = None


def picture(name):
    """A reference picture as an array, and the box the drawing fills in it."""
    im = bpy.data.images.load(f'{HOME}/SerpentHead_{name}.png'); w, h = im.size; a = np.empty(w * h * 4, 'f4'); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)[:, :, :3]
    ys, xs = np.nonzero(a.min(2) < .8); return a, xs.min(), xs.max(), ys.min(), ys.max()


def look_up(pic, u, v):
    a, x0, x1, y0, y1 = pic; return a[np.clip((y0 + v * (y1 - y0)).astype(int), 0, a.shape[0] - 1), np.clip((x0 + u * (x1 - x0)).astype(int), 0, a.shape[1] - 1)]


def hollow(ob):
    """0 on ridges and open faces, 1 deep in a groove."""
    me = ob.data; p = tripo.points(me).astype(float); n = np.empty(len(p) * 3, 'f4'); me.vertices.foreach_get('normal', n); n = n.reshape(-1, 3); n = np.stack((-n[:, 0], n[:, 2], -n[:, 1]), 1); e = tripo.edges(me)
    d = p[e[:, 1]] - p[e[:, 0]]; d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9); s, k = np.zeros(len(p)), np.zeros(len(p))
    for a, b, f in ((0, 1, 1), (1, 0, -1)): np.add.at(s, e[:, a], f * (d * n[e[:, a]]).sum(1)); np.add.at(k, e[:, a], 1)
    s /= np.maximum(k, 1)
    for _ in range(3): t = s.copy(); np.add.at(t, e[:, 0], s[e[:, 1]]); np.add.at(t, e[:, 1], s[e[:, 0]]); s = t / (k + 1)
    return np.clip(s / .13, 0, 1), n


def load():
    """Two meshes in the model's own size, painted: what stays on the skull and what hangs on the jaw."""
    global parts
    if parts: return parts
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{HOME}/serpentHead.glb'); new = [o for o in bpy.data.objects if o not in before]; obs = sorted((o for o in new if o.name.startswith('tripo_part')), key=lambda o: o.name)
    front, side = picture('Front'), picture('Side'); allp = []
    for o in obs: o.data.transform(o.matrix_world.copy()); o.parent = None; o.matrix_world.identity(); o.modifiers.clear(); tripo.weld(o); allp.append(tripo.points(o.data))
    lo, hi = np.concatenate(allp).min(0), np.concatenate(allp).max(0)
    for o, p in zip(obs, allp):
        k = int(o.name.split('_')[2].split('.')[0]); deep, n = hollow(o); x, y, z = p.T; deep = deep[:, None]
        face = np.isin(k, FACE) | ((k in (0, 8)) & (z > .075) & (y < .60)) | ((k in (0, 8)) & (z > .03) & (abs(x) < .15) & (y < .56))
        c = WHITE + (GROOVE - WHITE) * np.clip(deep * 1.6, 0, 1)
        if k in JADE: c = LEAF + (LEAF2 - LEAF) * np.maximum(deep, np.clip((.68 - y) / .12, 0, 1)[:, None] * .7)
        elif k in BONE: c = np.tile(TOOTH, (len(p), 1))
        elif k in TONGUE: c = RED + (DARK - RED) * np.maximum(deep, np.clip((.24 - z) / .10, 0, 1)[:, None])
        elif k in (24, 40): c = np.tile(DARK, (len(p), 1))
        u, v = (hi[0] - x) / (hi[0] - lo[0]), (y - lo[1]) / (hi[1] - lo[1]); f, s = look_up(front, u, v), look_up(side, (hi[2] - z) / (hi[2] - lo[2]), v); w = tripo.smooth(.25, .6, n[:, 2])[:, None]
        paint = np.where((w > .5), f, s); blue = SCALE + (SCALE2 - SCALE) * deep; warm = paint[:, 0] - paint[:, 2]; pale = paint.min(1) > .86
        paint = np.where(((warm > .03) & (paint.max(1) > .7))[:, None], TOOTH, np.where((warm > .10)[:, None], blue, np.where(pale[:, None], blue * .5 + .5 * WHITE, paint * .6 + blue * .4)))
        c = np.where(np.broadcast_to(np.asarray(face), len(p))[:, None], paint, c)
        if k in (25, 46): c[(np.hypot((abs(x) - .056) / .022, (y - .449) / .015) < 1) & (z > .40)] = DARK * .5      # nostrils
        tripo.paint_on(o, c)
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    bony = [o for o in obs if int(o.name.split('_')[2].split('.')[0]) in JAW]; parts = tripo.join('SkullHigh', [o for o in obs if o not in bony]), tripo.join('JawHigh', bony)
    for o in new:
        try: o.name
        except ReferenceError: continue
        if o not in parts: bpy.data.objects.remove(o)
    for o in parts: tripo.weld(o, 4e-4)
    return parts


def surface(x, y):
    """A point on the face, in the space of the head."""
    p = tripo.points(load()[0].data); near = np.hypot(p[:, 0] - x, p[:, 1] - y) < .012; return (np.array((x, y, p[near, 2].max())) - HINGE) * SIZE


def finish(ob, faces, turn, at):
    """Reduces, sets the hinge at `at` and closes the mouth by `turn` degrees."""
    tripo.reduce(ob, faces); p = (tripo.points(ob.data) - HINGE) * SIZE; a = math.radians(turn); y, z = p[:, 1] * math.cos(a) + p[:, 2] * math.sin(a), p[:, 2] * math.cos(a) - p[:, 1] * math.sin(a)
    tripo.put(ob.data, np.stack((p[:, 0], y, z), 1) + np.array(at)); c = np.stack([tripo.marked(ob, 'c%d' % k) for k in range(3)], 1); [ob.data.attributes.remove(ob.data.attributes[n]) for n in ('c0', 'c1', 'c2')]; tripo.ink(ob, c, .8); tripo.calm(ob, 1); return ob
