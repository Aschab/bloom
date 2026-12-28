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

A = dict(hips=(0, -.12, 0), lf=(-.20, 0, .26), rf=(.22, 0, -.24), tw=1.0, lfr=(0, 0), rfr=(0, 38))


def cycle(stride, height, bob, lean, period_arms, brush_a, sway=6):
    def fn(t):
        a = 2 * math.pi * t; p = dict(DEFAULT)
        def foot(ph, x):
            c, s = math.cos(a + ph), math.sin(a + ph)
            up = max(0.0, -s)
            return (x, up * height + max(0, -c) * .05, c * stride + lean * .004), (-28 * max(0, c) * up + 42 * max(0, -c) + 40 * up * max(0, -c), 4 if x > 0 else -4)
        p['lf'], p['lfr'] = foot(0, -.07); p['rf'], p['rfr'] = foot(math.pi, .07)
        p['hips'] = (0, -.07 + bob * math.cos(2 * a + .6), 0); p['hr'] = (lean * .55, 10 * math.cos(a), 3 * math.sin(a)); p['spine'] = (lean * .45, -20 * math.cos(a), -2 * math.sin(a))
        p['head'] = (lean * .1, 0, 0)
        p['lh'] = (-.27, 1.02 - .06 * math.cos(a), .05 - period_arms * math.cos(a)); p['bg'] = (78 - 6 * math.cos(a), .38, .94 + .03 * math.cos(2 * a)); p['ba'] = brush_a[0] + sway * math.cos(a), brush_a[1] + 3 * math.cos(2 * a)
        return p
    return fn


def idle(t):
    s = math.sin(2 * math.pi * t); p = dict(DEFAULT)
    p.update(hips=(0, -.06 + .008 * s, 0), hr=(0, 18, 0), spine=(4 + 1.5 * s, 4, 0), head=(-2 - s, 0, 0), lf=(-.17, 0, .14), rf=(.17, 0, -.12), lfr=(0, -12), rfr=(0, 34), bg=(70, .36, .93 + .01 * s), ba=(140, -28 + s), lh=(-.28, .93 + .01 * s, .10))
    return p


def surf(t):
    s, c = math.sin(2 * math.pi * t), math.cos(2 * math.pi * t); p = dict(DEFAULT)
    p.update(hips=(0, -.24 + .02 * s, 0), hr=(8, 72, 4 * s), spine=(14, -26, 3 * c), lift=.10, lf=(-.0, .05, .34), rf=(.02, .05, -.36), lfr=(0, 34), rfr=(0, 40), held=0.0, bp=(0, .02, -.10), ba=(0, 3 + 1.5 * s), lh=(-.50, 1.22 + .05 * c, .34), rh=(.42, 1.26 - .05 * c, -.42))
    return p


def fall(t):
    s = math.sin(2 * math.pi * t); p = dict(DEFAULT)
    p.update(hips=(0, 0, 0), hr=(8, 10, 0), spine=(8, 0, 0), lf=(-.13, .16, .14), rf=(.12, .02, -.16), lfr=(30, 0), rfr=(40, 0), lh=(-.48, 1.32 + .03 * s, .02), bg=(85, .46, 1.18 + .02 * s), ba=(140, 20))
    return p


GUARD = dict(A, hr=(4, 26, 0), spine=(6, 14, 0), bg=(55, .36, 1.0), ba=(120, -10))
OUT = dict(hips=(0, -.07, 0), hr=(0, 18, 0), spine=(4, 4, 0), lf=(-.17, 0, .14), rf=(.17, 0, -.12), tw=0.0, bg=(70, .36, .93), ba=(140, -28), spin=0.0, lift=0.0, tilt=0.0, held=1.0)
def atk(name, keys, marks, **k): return dict(name=name, len=keys[-1][0], keys=keys, marks=marks, **k)

clips = [
    dict(name='Idle', len=60, loop=True, fn=idle),
    dict(name='Run', len=18, loop=True, fn=cycle(.46, .26, .035, 22, .24, (168, -14))),
    dict(name='Sprint', len=15, loop=True, fn=cycle(.60, .34, .045, 40, .10, (176, 4), 3)),
    dict(name='Surf', len=30, loop=True, fn=surf),
    dict(name='Fall', len=20, loop=True, fn=fall),
    atk('Jump', [(0, dict(hips=(0, -.22, 0), spine=(18, 0, 0), bg=(80, .4, .8))), (4, dict(hips=(0, .04, 0), spine=(-6, 0, 0), hr=(4, 10, 0), lf=(-.10, .24, .16), rf=(.11, -.02, -.12), rfr=(50, 0), lh=(-.40, 1.45, .10), bg=(80, .44, 1.2), ba=(150, -10)), 'out'), (14, dict(lf=(-.13, .16, .14), rf=(.12, .02, -.16), lh=(-.48, 1.32, .02), bg=(85, .46, 1.18), ba=(140, 20)))], []),
    atk('Land', [(0, dict(hips=(0, -.30, 0), hr=(10, 14, 0), spine=(26, 0, 0), lf=(-.19, 0, .16), rf=(.20, 0, -.12), lh=(-.42, .80, .20), bg=(85, .44, .78), ba=(140, -12))), (8, OUT)], []),
    atk('Dodge', [(0, dict(hips=(0, -.20, 0), hr=(26, 10, 0), spine=(20, 0, 0), bg=(100, .4, .8), ba=(170, 0))), (3, dict(hips=(0, -.40, .05), hr=(40, 24, 0), spine=(28, 0, 0), lf=(-.12, 0, .46), rf=(.12, .04, -.58), rfr=(50, 0), lh=(-.34, .62, .10), bg=(110, .44, .72), ba=(176, 6)), 'out'), (8, dict(hips=(0, -.36, .02))), (11, dict(OUT, hips=(0, -.14, 0)))], []),
    atk('Hit', [(0, dict(hr=(-10, 0, 0), spine=(-18, -20, 8))), (3, dict(hips=(0, -.14, -.12), hr=(-14, -10, 0), spine=(-22, -26, 10), head=(-14, 0, 8), rf=(.18, 0, -.40), lh=(-.46, 1.15, .10), bg=(95, .5, 1.05), ba=(120, 30)), 'out'), (12, OUT)], []),
    atk('Death', [(0, dict(hr=(-10, 0, 0), spine=(-16, 0, 0))), (10, dict(hips=(0, -.46, -.05), hr=(6, 0, 0), spine=(20, 0, 0), lf=(-.16, 0, .22), rf=(.16, .02, -.36), rfr=(60, 0), lh=(-.25, .50, .25), bg=(40, .36, .72), ba=(30, 70), tw=0.0)), (24, dict(hips=(0, -.56, 0), hr=(18, 0, 0), spine=(44, 0, 0), head=(50, 0, 0), look=0.0, bg=(20, .34, .66), ba=(10, 78))), (45, dict(spine=(48, 0, 0)))], []),

    # Red: heavy circular sweeps
    atk('R1', [(0, GUARD), (6, dict(hips=(.03, -.16, -.06), hr=(2, 48, 0), spine=(4, 40, -4), bg=(80, .40, 1.12), ba=(150, 10)), 'out'), (9, dict(hips=(0, -.22, .06), hr=(8, 0, 0), spine=(10, 0, 0), bg=(15, .52, 1.06), ba=(20, -6)), 'in'), (12, dict(hips=(-.03, -.24, .10), hr=(10, -34, 0), spine=(8, -40, 4), bg=(-50, .46, 1.02), ba=(-105, -8), lf=(-.24, 0, .38)), 'out'), (17, dict(bg=(-62, .44, 1.0), ba=(-125, -10))), (25, dict(OUT, hr=(0, -10, 0)))], [6, 12, 25]),
    atk('R2', [(0, dict(A, hr=(8, -34, 0), spine=(8, -36, 0), bg=(-55, .44, 1.02), ba=(-115, -8))), (5, dict(hr=(2, -46, 0), spine=(2, -44, 4), bg=(-75, .40, 1.2), ba=(-150, 18)), 'out'), (8, dict(hips=(.05, -.18, .10), hr=(6, 26, 0), spine=(8, 34, 0), bg=(45, .50, 1.12), ba=(95, 6), rf=(.24, 0, .10)), 'in'), (10, dict(hr=(4, 40, 0), spine=(4, 40, 0), bg=(70, .42, 1.3), ba=(140, 34))), (13, dict(hips=(-.02, -.26, .16), hr=(14, -26, 0), spine=(16, -34, 6), bg=(-42, .46, .92), ba=(-85, -24), lf=(-.24, 0, .42)), 'in'), (18, dict(bg=(-55, .44, .90), ba=(-110, -26))), (26, OUT)], [5, 13, 26]),
    atk('R3', [(0, dict(A, hr=(4, 30, 0), spine=(4, 30, 0), bg=(80, .42, 1.05), ba=(120, 0))), (7, dict(hips=(0, -.30, -.04), hr=(10, 60, 0), spine=(10, 46, 0), bg=(100, .42, .92), ba=(165, -8)), 'out'), (10, dict(spin=-150.0, hips=(0, -.20, 0), hr=(8, 20, 0), spine=(4, 10, 0), bg=(70, .54, 1.05), ba=(80, 0), tw=.4), 'in'), (13, dict(spin=-330.0, tw=0.0, hips=(0, -.30, .04), lf=(-.28, 0, .36), rf=(.30, 0, -.34)), 'lin'), (16, dict(spin=-360.0, hips=(-.04, -.38, .06), hr=(12, 26, 0), spine=(6, 24, -8), bg=(78, .62, 1.06), ba=(88, -4), lh=(-.30, .92, -.20), lf=(-.36, 0, .34), rf=(.30, 0, -.36)), 'out'), (24, dict(bg=(82, .60, 1.04), ba=(95, -8))), (36, dict(OUT, spin=-360.0))], [7, 13, 36]),

    # Green: planted, vertical, rooted
    atk('G1', [(0, GUARD), (4, dict(hips=(0, -.02, -.05), hr=(-6, 14, 0), spine=(-10, 8, 0), bg=(25, .30, 1.42), ba=(20, 72)), 'out'), (8, dict(hips=(0, -.30, .12), hr=(16, 0, 0), spine=(24, 0, 0), bg=(6, .52, .92), ba=(2, -38), lf=(-.20, 0, .46)), 'in'), (13, dict(hips=(0, -.32, .12))), (20, OUT)], [4, 8, 20]),
    atk('G2', [(0, dict(A, bg=(8, .50, .95), ba=(4, -34), spine=(18, 0, 0))), (5, dict(hips=(0, -.24, .14), hr=(10, 0, 0), spine=(24, 0, 0), bg=(0, .60, .98), ba=(0, -24)), 'out'), (10, dict(hips=(0, -.20, -.18), hr=(-10, 30, 0), spine=(-14, 30, 0), bg=(60, .34, 1.36), ba=(60, 58), rf=(.24, 0, -.40)), 'in'), (15, dict(bg=(66, .34, 1.38), ba=(70, 64))), (22, OUT)], [5, 10, 22]),
    atk('G3', [(0, GUARD), (6, dict(lift=.50, hips=(0, .02, 0), hr=(-12, 0, 0), spine=(-18, 0, 0), bg=(5, .20, 1.72), ba=(180, 62), lf=(-.14, .20, .06), rf=(.14, .24, -.16), lfr=(30, 0), rfr=(50, 0)), 'out'), (10, dict(lift=0.0, hips=(0, -.42, .06), hr=(20, 0, 0), spine=(32, 0, 0), bg=(0, .44, .86), ba=(0, -62), lf=(-.28, 0, .30), rf=(.28, 0, -.30), lfr=(0, -20), rfr=(0, 30)), 'in'), (18, dict(hips=(0, -.44, .06))), (30, OUT)], [6, 10, 30]),

    # Blue: low lunges that travel
    atk('B1', [(0, GUARD), (3, dict(hips=(0, -.28, -.08), hr=(14, 40, 0), spine=(14, 24, 0), bg=(85, .36, .92), ba=(8, 2)), 'out'), (6, dict(hips=(0, -.36, .14), hr=(28, 12, 0), spine=(22, 6, 0), bg=(16, .60, .98), ba=(0, -3), lf=(-.12, 0, .56), rf=(.14, .03, -.66), rfr=(48, 0), tw=.4), 'in'), (11, dict(hips=(0, -.34, .14))), (18, OUT)], [3, 8, 18]),
    atk('B2', [(0, dict(A, hips=(0, -.28, .05), hr=(20, 10, 0), bg=(-20, .5, .95), ba=(-60, -10))), (4, dict(hr=(18, -40, -8), spine=(14, -34, -8), bg=(-70, .42, .92), ba=(-140, 0)), 'out'), (8, dict(hips=(.10, -.38, .12), hr=(20, 30, 16), spine=(12, 30, 14), bg=(55, .56, .82), ba=(85, -8), lf=(-.30, 0, .10), rf=(.36, 0, .22), tw=.2), 'in'), (13, dict(bg=(72, .54, .84), ba=(118, -4))), (20, OUT)], [4, 9, 20]),
    atk('B3', [(0, dict(A, hips=(0, -.30, 0), bg=(80, .40, .75), ba=(120, -30))), (4, dict(hips=(0, -.42, 0), hr=(24, 40, 0), spine=(24, 20, 0), bg=(70, .42, .62), ba=(70, -34)), 'out'), (8, dict(lift=.32, hips=(0, .02, .08), hr=(-8, -20, 0), spine=(-16, -20, 0), bg=(-10, .38, 1.62), ba=(-10, 78), lf=(-.10, .22, .18), rf=(.12, .02, -.10), rfr=(50, 0)), 'in'), (14, dict(lift=.26, bg=(-30, .34, 1.66), ba=(-60, 84))), (20, dict(OUT, hips=(0, -.20, 0))), (25, OUT)], [4, 9, 25]),

    atk('AirR', [(0, dict(hr=(-10, 0, 0), spine=(-16, 0, 0), bg=(5, .20, 1.74), ba=(180, 60), tw=1.0, lf=(-.12, .30, .10), rf=(.12, .34, -.10))), (5, dict(hr=(16, 0, 0), spine=(26, 0, 0), bg=(0, .40, .85), ba=(0, -76), lf=(-.14, .34, -.06), rf=(.14, .40, -.20), lfr=(50, 0), rfr=(60, 0)), 'in'), (12, dict(bg=(0, .40, .85))), (16, dict(hips=(0, -.44, 0), hr=(14, 0, 0), spine=(30, 0, 0), lf=(-.28, 0, .28), rf=(.26, 0, -.28), lfr=(0, -14), rfr=(0, 30)), 'out'), (28, OUT)], [5, 12, 28]),
    atk('AirG', [(0, dict(bg=(40, .34, 1.5), ba=(60, 40), tw=0.0, lf=(-.12, .2, .1), rf=(.12, .26, -.1))), (4, dict(bg=(20, .26, 1.66), ba=(120, 14)), 'out'), (12, dict(spin=-720.0, ba=(100, 4), lh=(-.55, 1.35, .05)), 'lin'), (20, dict(OUT, spin=-720.0))], [4, 12, 20]),
    atk('AirB', [(0, dict(hr=(20, 20, 0), bg=(80, .36, 1.1), ba=(10, 0), lf=(-.1, .3, 0), rf=(.1, .3, -.2))), (3, dict(hr=(62, 0, 0), spine=(8, 0, 0), head=(-10, 0, 0), bg=(10, .60, 1.05), ba=(0, -4), lf=(-.08, .62, -.50), rf=(.08, .56, -.56), lfr=(80, 0), rfr=(80, 0), tw=0.0, lh=(-.32, .95, -.32)), 'out'), (10, dict(bg=(10, .60, 1.05))), (18, OUT)], [3, 10, 18]),

    # Black: counter cuts
    atk('KR', [(0, dict(A, hips=(0, -.36, 0), hr=(14, -40, 0), spine=(18, -34, 0), bg=(-70, .40, .78), ba=(-140, -20))), (3, dict(hips=(0, -.40, -.05)), 'out'), (7, dict(hips=(.05, -.30, .18), hr=(4, 24, 0), spine=(-4, 30, -10), bg=(34, .56, 1.32), ba=(48, 34), lf=(-.30, 0, .50), rf=(.26, 0, -.44), tw=.6), 'in'), (15, dict(bg=(40, .56, 1.36), ba=(56, 38))), (24, OUT)], [3, 9, 24]),
    atk('KG', [(0, dict(A, bg=(0, .2, 1.6), ba=(0, -80), lift=.15)), (3, dict(lift=.25), 'out'), (6, dict(lift=0.0, hips=(0, -.44, 0), hr=(14, 0, 0), spine=(26, 0, 0), bg=(0, .30, .92), ba=(0, -84), lf=(-.28, 0, .16), rf=(.28, 0, -.16)), 'in'), (14, dict(hips=(0, -.45, 0))), (22, OUT)], [3, 9, 22]),
    atk('KB', [(0, dict(A, hips=(0, -.40, 0), hr=(20, 60, 0), spine=(18, 34, 0), bg=(110, .36, .85), ba=(178, 0))), (3, dict(hips=(0, -.42, -.05)), 'out'), (6, dict(hips=(0, -.36, .10), hr=(18, -40, 0), spine=(12, -30, 0), bg=(-50, .56, 1.05), ba=(-70, 4), lf=(-.14, 0, .56), rf=(.16, 0, -.60), tw=0.0), 'in'), (14, dict(bg=(-58, .55, 1.05), ba=(-80, 2))), (24, OUT)], [3, 9, 24]),

    # White: large masterstrokes
    atk('WR', [(0, dict(A, hips=(0, -.36, 0), bg=(60, .3, .9))), (5, dict(lift=1.5, hips=(0, .02, 0), hr=(-16, 0, 0), spine=(-26, 0, 0), bg=(5, .20, 1.78), ba=(180, 40), lf=(-.12, .34, -.10), rf=(.12, .40, -.26), lfr=(50, 0), rfr=(60, 0)), 'out'), (9, dict(lift=1.4)), (13, dict(lift=0.0, hips=(0, -.46, .10), hr=(24, 0, 0), spine=(36, 0, 0), bg=(0, .52, .74), ba=(0, -20), lf=(-.32, 0, .34), rf=(.30, 0, -.34), lfr=(0, -18), rfr=(0, 34)), 'in'), (26, dict(hips=(0, -.47, .10))), (36, OUT)], [5, 23, 36]),
    atk('WG', [(0, dict(A, bg=(30, .3, 1.3), ba=(40, 40))), (5, dict(hips=(0, .02, 0), hr=(-6, 0, 0), spine=(-12, 0, 0), bg=(10, .16, 1.76), ba=(90, 20), tw=0.0, lh=(-.42, 1.5, .1), lf=(-.12, 0, .04), rf=(.12, 0, -.04)), 'out'), (23, dict(ba=(810, 24), lift=.3), 'lin'), (28, dict(lift=0.0, hips=(0, -.30, 0), bg=(20, .36, 1.1), ba=(800, -30)), 'in'), (36, dict(OUT, ba=(860, -28)))], [5, 23, 36]),
    atk('WB', [(0, dict(A, hips=(0, -.30, 0), hr=(10, 60, 0), spine=(8, 40, 0), bg=(100, .34, 1.0), ba=(6, 4))), (5, dict(hips=(0, -.38, -.14), bg=(115, .40, 1.0)), 'out'), (9, dict(hips=(0, -.36, .20), hr=(26, 4, 0), spine=(18, 0, 0), bg=(8, .64, 1.05), ba=(0, 0), lf=(-.18, 0, .60), rf=(.18, .02, -.62), rfr=(45, 0)), 'in'), (24, dict(hips=(0, -.34, .20))), (36, OUT)], [5, 23, 36]),
    atk('Ascend', [(0, dict(hips=(0, -.30, 0), spine=(24, 0, 0), bg=(20, .3, .9), ba=(0, 80), tw=1.0)), (12, dict(lift=.7, hips=(0, .02, 0), hr=(-8, 0, 0), spine=(-16, 0, 0), head=(-18, 0, 0), bg=(40, .34, 1.70), ba=(30, 84), tw=0.0, lh=(-.55, 1.42, .05), lf=(-.08, .02, 0), rf=(.08, .10, -.06), lfr=(50, 0), rfr=(55, 0)), 'out'), (30, dict(lift=.75)), (40, OUT)], [12, 30, 40]),
]
table = rig.animate(clips)
export('Girl', [rig.ob, body, brush], table)
if '--preview' in sys.argv:
    out = sys.argv[sys.argv.index('--preview') + 1]
    T = {c['name']: c for c in table}
    def at(n, *f): return [T[n]['start'] + x for x in f]
    preview(out + '/girl_a.png', at('Idle', 0) + at('Run', 0, 4, 9, 13) + at('Sprint', 0, 4) + at('Surf', 0) + at('Dodge', 4) + at('Jump', 4) + at('Fall', 0) + at('Land', 1) + at('Hit', 3) + at('Death', 12, 30) + at('Ascend', 20))
    preview(out + '/girl_b.png', at('R1', 6, 9, 12, 17) + at('R2', 5, 8, 10, 13) + at('R3', 7, 10, 13, 18) + at('G1', 4, 6, 8) + at('G2', 5, 8, 10) + at('G3', 6, 8, 12) + at('B1', 3, 6) + at('B2', 4, 8) + at('B3', 4, 8))
