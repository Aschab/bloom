import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
SKIN, HAIR, WHITE, INK, RED, DRED, WRAP, GOLD, BROWN = map(srgb, ('f0c9a4', '1d1a20', 'f3ead6', '2a2630', 'cf3a2b', '9c2620', '4a3a3a', 'd9a53a', '6b4527'))
FACE = srgb('1d1a20', 0)

reset(); rig = Rig(1.0)
m = Mesh()
# hakama: wide trousers gathered under the knee
m.tube([((0, 1.06, 0), .125, .095, 'Spine'), ((0, .98, 0), .150, .120, 'Hips'), ((0, .88, 0), .175, .140, 'Hips'), ((0, .80, 0), .165, .13, 'Hips')], RED, sides=12)
for s, x in (('Left', -1), ('Right', 1)):
    ul, ll, fo, ua, la, ha = (s + k for k in ('UpperLeg', 'LowerLeg', 'Foot', 'UpperArm', 'LowerArm', 'Hand'))
    m.tube([((x * .085, .92, 0), .10, .115, {'Hips': .6, ul: .4}), ((x * .10, .78, 0), .125, .14, ul), ((x * .115, .60, .005), .150, .16, ul),
            ((x * .12, .46, .01), .160, .17, {ul: .5, ll: .5}), ((x * .115, .34, 0), .135, .145, ll), ((x * .105, .27, 0), .070, .075, ll, DRED)], RED, sides=10)
    m.tube([((x * .10, .30, 0), .050, .055, ll), ((x * .10, .18, 0), .042, .046, ll), ((x * .10, .08, 0), .040, .045, ll)], WRAP, sides=8)
    m.tube([((x * .10, .135, 0), .050, .054, ll), ((x * .10, .110, 0), .050, .054, ll)], RED, sides=8)
    m.box((x * .10, .055, .04), (.075, .06, .20), WRAP, fo, taper=.8); m.box((x * .10, .014, .045), (.10, .028, .25), BROWN, fo)
    # kimono sleeve, forearm wrap, hand
    m.tube([((x * .10, 1.36, 0), .075, .080, 'Chest'), ((x * .19, 1.355, 0), .085, .085, {'Chest': .3, ua: .7}), ((x * .30, 1.34, 0), .105, .095, ua),
            ((x * .43, 1.31, -.01), .150, .105, {ua: .6, la: .4}), ((x * .47, 1.30, -.01), .155, .105, {ua: .4, la: .6}, INK)], WHITE, sides=10)
    m.tube([((x * .38, 1.35, -.01), .040, .040, ua), ((x * .48, 1.35, -.01), .038, .038, la), ((x * .55, 1.35, 0), .036, .036, la)], SKIN)
    m.tube([((x * .54, 1.35, 0), .043, .043, la), ((x * .66, 1.35, 0), .036, .036, la)], WRAP)
    m.ball((x * .705, 1.35, 0), (.050, .032, .040), SKIN, ha, 8, 4)
# torso, collar, sash
m.tube([((0, 1.02, 0), .125, .095, 'Spine'), ((0, 1.15, 0), .135, .100, {'Spine': .5, 'Chest': .5}), ((0, 1.27, 0), .155, .110, 'Chest'), ((0, 1.36, 0), .145, .095, 'Chest'), ((0, 1.425, 0), .065, .060, 'Chest')], WHITE, sides=12)
m.tube([((0, 1.01, 0), .150, .118, 'Spine'), ((0, 1.05, 0), .152, .120, 'Spine'), ((0, 1.13, 0), .146, .114, 'Spine')], DRED, sides=12)
m.tube([((0, 1.40, 0), .078, .070, 'Chest'), ((0, 1.445, 0), .062, .058, 'Chest')], RED, sides=10)
for x in (-1, 1): m.tube([((x * .02, 1.06, -.125), .035, .02, 'Spine'), ((x * .10, 1.10, -.150), .05, .022, 'Spine'), ((x * .03, 1.07, -.135), .02, .02, 'Spine')], RED, sides=6)
# coat tails
for x in (-1, 1):
    m.sheet([[(x * .02, 1.03, -.115), (x * .10, 1.03, -.10), (x * .15, 1.03, -.03)], [(x * .03, .88, -.185), (x * .15, .88, -.165), (x * .215, .89, -.06)],
             [(x * .05, .72, -.23), (x * .19, .70, -.21), (x * .27, .73, -.09)], [(x * .08, .60, -.25), (x * .23, .55, -.23), (x * .30, .62, -.10)]],
            WHITE, ['Spine', 'Hips', {'Hips': .8, ('Left' if x < 0 else 'Right') + 'UpperLeg': .2}, {'Hips': .7, ('Left' if x < 0 else 'Right') + 'UpperLeg': .3}])
# satchel and strap
m.box((-.20, .90, -.03), (.09, .15, .20), GOLD, 'Hips', (0, 12, 4)); m.box((-.215, .945, -.03), (.10, .07, .21), srgb('c08a2a'), 'Hips', (0, 12, 4))
m.tube([((-.18, 1.0, -.06), .022, .012, 'Spine'), ((-.04, 1.20, -.120), .022, .012, 'Chest'), ((.10, 1.39, -.070), .022, .012, 'Chest')], BROWN, sides=6)
m.tube([((-.18, 1.0, .06), .022, .012, 'Spine'), ((-.03, 1.20, .118), .022, .012, 'Chest'), ((.10, 1.39, .070), .022, .012, 'Chest')], BROWN, sides=6)
# head
m.tube([((0, 1.40, 0), .040, .042, 'Neck'), ((0, 1.50, .005), .038, .040, 'Head')], SKIN)
m.ball((0, 1.565, .012), (.082, .105, .090), SKIN, 'Head', 12, 8)
m.ball((0, 1.595, -.012), (.100, .105, .105), HAIR, 'Head', 12, 6, lo=-5)
m.ball((0, 1.560, -.045), (.092, .105, .075), HAIR, 'Head', 10, 6)
for i, (a, l) in enumerate(((-52, .15), (-30, .095), (-10, .075), (12, .08), (32, .10), (54, .15))):
    y = math.radians(a); p = Vector((math.sin(y) * .088, 1.645, math.cos(y) * .088))
    m.tube([(tuple(p), .026, .016, 'Head'), ((p.x * 1.14, 1.645 - l * .55, p.z * 1.12), .020, .012, 'Head'), ((p.x * 1.10, 1.645 - l, p.z * 1.07), .003, .003, 'Head')], HAIR, sides=5)
for x in (-1, 1): m.ball((x * .034, 1.562, .096), (.013, .017, .006), FACE, 'Head', 6, 4)
m.tube([((0, 1.66, -.085), .045, .045, 'Head'), ((0, 1.675, -.115), .042, .042, 'Head')], RED, sides=8)
body = m.build('Girl', rig)

w = Mesh()  # brush: weapon bone is the grip, tip at +1.15
def ring(y, r, c=None): return ((.9, .6 + y, 0), r, r, 'Weapon') + ((c,) if c else ())
w.tube([ring(-.72, .012), ring(-.70, .030), ring(-.64, .028)], GOLD, sides=8)
w.tube([ring(-.64, .022), ring(.0, .025), ring(.46, .030)], INK, sides=8)
for y in (-.40, -.10, .22): w.tube([ring(y, .030), ring(y + .05, .031)], RED, sides=8)
w.tube([ring(.44, .034), ring(.48, .050), ring(.56, .054), ring(.60, .046)], GOLD, sides=10)
w.tube([ring(.58, .044, WHITE), ring(.68, .082, WHITE), ring(.80, .090, WHITE), ring(.94, .066, srgb('8f8580')), ring(1.06, .032, INK), ring(1.15, .003, INK)], WHITE, sides=10)
brush = w.build('Brush', rig)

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
