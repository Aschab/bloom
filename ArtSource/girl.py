import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
import tripo, numpy as np
from tripo import smooth
SKIN, WHITE, INK, RED, GOLD = map(srgb, ('f0c9a4', 'f3ead6', '2a2630', 'cf3a2b', 'd9a53a'))
PAINT = MODELS + '/Girl.jpg'
reset(); rig = Rig(1.0); quick = '--quick' in sys.argv      # quick: keep the last painted texture

# the pose the model was made in, measured on it
POSE = {}
for s, x in (('Left', -1), ('Right', 1)):
    sh, el, wr, tip = (x * .150, 1.375, 0), (x * .203, 1.140, .040), (x * .272, .930, .085), (x * .290, .830, .100)
    hip, kn, an = (x * .090, .880, 0), (x * .172, .490, .035), (x * .250, .092, .020); a = math.radians(20)
    POSE.update({s + 'UpperArm': (sh, el), s + 'LowerArm': (el, wr), s + 'Hand': (wr, tip), s + 'UpperLeg': (hip, kn), s + 'LowerLeg': (kn, an), s + 'Foot': (an, (an[0] + x * .14 * math.sin(a), .022, an[2] + .14 * math.cos(a)))})


def arms(p, known=None):
    """Which arm a point belongs to, 0..1 for left and right. Soft over the shoulder, sharp below the armpit. known: the same answer, carried along by the mesh."""
    x, y, z = p.T; out = {}
    for s, k in (('Left', -1), ('Right', 1)):
        sx = x * k; w, d, _ = tripo.chain(p, [POSE[s + 'UpperArm'][0], POSE[s + 'UpperArm'][1], POSE[s + 'Hand'][0], POSE[s + 'Hand'][1]], [.05, .03])
        h = [.80, .82, .84, .86, .89, .92, .95, .98, 1.01, 1.04, 1.07, 1.10, 1.13, 1.16, 1.19, 1.22, 1.30, 1.42]      # the gap between arm and body, in front and behind
        front, behind = np.interp(y, h, [.256, .247, .2345, .236, .222, .228, .222, .212, .197, .180, .165, .133, .123, .1165, .116, .120, .122, .128]), np.interp(y, h, [.262, .258, .252, .268, .258, .247, .228, .214, .197, .180, .165, .133, .123, .1165, .116, .120, .122, .128])
        soft = np.interp(y, [1.185, 1.24, 1.33], [.010, .026, .046]); m = smooth(-1, 1, (sx - behind - (front - behind) * np.clip((z - .06) / .07, 0, 1)) / soft); m = m * (y > .795) * ((z > .047) | (y > .935)) * (1 - smooth(1.44, 1.47, y)); m = np.where(y < 1.195, m > .5, m) * 1.0; out[s] = (m if known is None else known[s]), w
    return out


def weights(p, known):
    x, y, z = p.T; w = {b: np.zeros(len(p)) for b in rig.bones}; rest = np.ones(len(p))
    for s, (m, seg) in arms(p, known).items():
        for b, k in zip(('UpperArm', 'LowerArm', 'Hand'), seg): w[s + b] += m * k
        rest -= m
    # legs, hakama and coat share one field, so that cloth never cuts through cloth
    leg = 1 - smooth(.64, .96, y); right = smooth(-1, 1, x / np.interp(y, [.45, .70], [.015, .070]))
    low = 1 - smooth(.39, .59, y); foot = 1 - smooth(.075, .125, y)
    for s, k in (('Left', 1 - right), ('Right', right)): w[s + 'UpperLeg'] += rest * leg * k * (1 - low); w[s + 'LowerLeg'] += rest * leg * k * low * (1 - foot); w[s + 'Foot'] += rest * leg * k * foot
    up = rest * (1 - leg); a, b, neck = smooth(.98, 1.06, y), smooth(1.10, 1.24, y), np.hypot(x + .007, z - .015) < .041; c, d = smooth(1.42, 1.46, y) * neck, np.where(neck, smooth(1.455, 1.50, y), y > np.interp(z, [-.03, .02, .055], [1.479, 1.473, 1.458]))
    w['Hips'] += up * (1 - a); w['Spine'] += up * a * (1 - b); up = up * a * b; w['Chest'] += up * (1 - np.maximum(c, d)); w['Neck'] += up * np.maximum(c - d, 0); w['Head'] += up * d
    return {b: k for b, k in w.items() if k.any()}


def girl():
    hi = tripo.load('Girl', 1.72); tripo.weld(hi); paint = tripo.picture(hi); x, y, z = tripo.points(hi.data).T
    back = np.interp(y, [.70, .85, .9, 1.0, 1.1, 1.45, 1.56, 1.60, 1.64, 1.72], [-.20, -.165, -.148, -.115, -.092, -.082, -.084, -.095, -.108, -.108])
    tripo.drop(hi, ((z < back) & (abs(x) < .13) & (y > .80)) | ((abs(x) < .055) & (z < -.10) & (y < .735) & (y > .36)))      # the ponytail and the stiff belt end: both are cloth of their own in the game
    tripo.drop(hi, tripo.islands(hi.data) > 0); tripo.reduce(hi, 400000)
    p = tripo.points(hi.data); a = arms(p); tripo.split(hi, a['Left'][0] + a['Right'][0] > .5, p[:, 1] < 1.195); [tripo.mark(hi, s, m) for s, (m, _) in a.items()]; tripo.drop(hi, np.isin(tripo.islands(hi.data), np.nonzero(np.bincount(tripo.islands(hi.data)) < 400)[0])); tripo.close(hi)
    lo = tripo.copy(hi, 'Girl'); x, y, z = tripo.points(lo.data).T; tripo.reduce(lo, 26000, np.where((y > 1.47) & (z > .02), .8, np.where(y > 1.46, .5, 0.0))); l = tripo.islands(lo.data); tripo.drop(lo, np.bincount(l)[l] < 24)
    return hi, lo, paint


def stick():
    """The handle: Tripo's lacquer and gold. It comes upside down, so it is turned over; its broom is cut off."""
    hi = tripo.load('Brush', 1.9); tripo.weld(hi); paint = tripo.picture(hi); p = tripo.points(hi.data); tripo.drop(hi, p[:, 1] < .352); tripo.close(hi); p = tripo.points(hi.data); k = 1.30 / 1.548
    lum = tripo.sample(hi.data, paint).mean(1); lum = np.clip(.45 + .60 * lum / lum.mean(), .55, 1.12)[:, None]; bands = [(0, INK), (.395, GOLD), (.505, INK), (.54, RED), (.665, INK), (1.15, RED), (1.19, GOLD), (1.255, INK), (1.32, GOLD), (1.385, INK), (1.735, RED), (1.80, GOLD), (1.875, INK)]      # lacquer and gold in clear bands, the carving stays
    c = np.array([b[1][:3] for b in bands])[np.searchsorted([b[0] for b in bands], p[:, 1], side='right') - 1]; tripo.ink(hi, np.clip(c * lum, 0, 1))
    tripo.put(hi.data, np.stack((p[:, 0] * k + .9, .6 + .58 - (p[:, 1] - .352) * k, -p[:, 2] * k), 1)); lo = tripo.copy(hi, 'Handle'); tripo.reduce(lo, 3200); return hi, lo


def bristles():
    """Full white hair with an ink-soaked tip."""
    m = Mesh(); white, warm, ink_ = srgb('fbf3e2'), srgb('d9cbb4'), srgb('201c26')
    prof = [(.55, .066, .9), (.60, .080, .5), (.67, .100, .15), (.75, .112, 0), (.84, .108, 0), (.92, .092, .05), (.985, .072, .75), (1.05, .046, 1), (1.11, .020, 1), (1.16, .002, 1)]; n = 20; rows = []
    for i, (y, r, d) in enumerate(prof):
        row = []
        for k in range(n):
            t = 2 * math.pi * k / n; lock = 1 + (.055 if k % 2 else -.03) * min(1, i / 3) * (1 if i < 9 else 0); jag = (.030 if k % 4 == 1 else -.016 if k % 4 == 3 else 0) * (1 if 5 < i < 8 else 0)
            c = [a + (b - a) * (d if i > 3 else d * .8) for a, b in zip(white, ink_ if i > 3 else warm)]; row.append(m.vert((.9 + math.cos(t) * r * lock, .6 + y + jag, math.sin(t) * r * lock), tuple(c), 'Weapon'))
        rows.append(row)
    for a, b in zip(rows, rows[1:]): m.f += [(a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]) for k in range(n)]
    return m.build('Bristles', rig)


def satchel():
    """Yellow painter's bag on the left hip, with its brushes. Hangs where the strap of the body ends."""
    y0, bag, flap, red, wood = -138, srgb('d99a35'), srgb('eab04a'), srgb('c8322a'), srgb('6b4527'); s, c = math.sin(math.radians(y0)), math.cos(math.radians(y0))
    def at(a, b, d): return (-.158 + a * c + d * s, .925 + b, -.152 - a * s + d * c)      # along the bag, up, outwards
    def slab(m, w, h, d, y, z, col, r, n=5):
        ring = [(math.cos(t) * r + (w / 2 - r) * (1 if math.cos(t) > 0 else -1), math.sin(t) * r + (h / 2 - r) * (1 if math.sin(t) > 0 else -1)) for t in (2 * math.pi * (k + .5) / (4 * n) for k in range(4 * n))]; rows = []
        for u, k in ((-.5, .90), (-.36, 1), (.36, 1), (.5, .90)): rows.append([m.vert(at(a * k, y + b * k, z + d * u), col, 'Hips') for a, b in ring])
        for a, b in zip(rows, rows[1:]): m.f += [(a[k], a[(k + 1) % len(ring)], b[(k + 1) % len(ring)], b[k]) for k in range(len(ring))]
        m.f += [tuple(rows[0][::-1]), tuple(rows[-1])]
    m = Mesh(); slab(m, .200, .150, .070, 0, 0, bag, .030); slab(m, .212, .094, .030, .034, .032, flap, .034); slab(m, .150, .030, .060, .066, 0, wood, .012, 2)
    for k in range(5): t = 2 * math.pi * k / 5 + .3; m.tube([(at(math.cos(t) * .019, .036 + math.sin(t) * .019, .049 + e), r, r, 'Hips') for e, r in ((-.004, .012), (.002, .010))], red, sides=6)
    m.tube([(at(0, .036, .048), .008, .008, 'Hips'), (at(0, .036, .054), .006, .006, 'Hips')], srgb('f6d27a'), sides=6); m.tube([(at(0, -.004, .046), .010, .010, 'Hips'), (at(0, -.004, .056), .009, .009, 'Hips')], wood, sides=6)
    for k, (a, h, lean) in enumerate(((-.062, .105, -.018), (-.036, .135, -.006), (-.010, .115, .004), (.018, .142, .010), (.044, .110, .022), (.064, .126, .030))):
        p = [at(a + lean * u, .055 + h * u, -.004 + .010 * (k % 2)) for u in (0, .62, .70, .84, 1)]; tip = (INK, srgb('c8322a'), srgb('2b62b8'))[k % 3]
        m.tube([(p[0], .0055, .0055, 'Hips', wood), (p[1], .006, .006, 'Hips', wood), (p[2], .009, .009, 'Hips', WHITE), (p[3], .010, .010, 'Hips', WHITE), (p[4], .001, .001, 'Hips', tip)], WHITE, sides=6)
    return m.build('Satchel', rig)


hi, body, paint = girl(); hs, handle = stick(); hair = bristles(); bag = satchel()
tripo.unwrap(body, (0, 0, .87, .87)); tripo.unwrap(handle, (.885, .02, .995, .98), .01)
img = bpy.data.images.new('Paint', 2048, 2048); img.generated_color = (1, 1, 1, 1)
if not quick:
    tripo.glow(hi, paint); tripo.bake(hi, body, img); tripo.glow(hs, attribute='Col'); tripo.bake(hs, handle, img, .01)
    img.filepath_raw = PAINT; img.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 92; img.save(quality=92)
for o in (hi, hs): bpy.data.objects.remove(o)
p = tripo.points(body.data); w = weights(p, {s: tripo.marked(body, s) for s in ('Left', 'Right')}); tripo.put(body.data, tripo.straighten(p, w, rig.bones, POSE)); tripo.bind(body, rig, w)
y = p[:, 1]; tripo.ink(body, line=np.where((y > 1.50) & (p[:, 2] > .05), .35, .7)); tripo.calm(body, 2)
tripo.bind(handle, rig, {'Weapon': np.ones(len(handle.data.vertices))}); tripo.ink(handle, line=.8); tripo.calm(handle, 1)
for o in (hair, bag): uv = o.data.uv_layers.new(name='UV'); uv.data.foreach_set('uv', [.94, .995] * len(o.data.loops))      # a white spot of the texture: these keep their vertex colours
tripo.only(body); bag.select_set(True); bpy.ops.object.join()
tripo.only(handle); hair.select_set(True); bpy.ops.object.join(); brush = handle; brush.name = brush.data.name = 'Brush'

import moves
table = rig.animate(moves.clips(rig))
export('Girl', [rig.ob, body, brush], table)
if '--preview' in sys.argv:
    out = sys.argv[sys.argv.index('--preview') + 1]
    T = {c['name']: c for c in table}
    def at(n, *f): return [T[n]['start'] + x for x in f]
    preview(out + '/girl.png', [f for c in table for f in at(c['name'], (c['end'] - c['start']) // 2)])
