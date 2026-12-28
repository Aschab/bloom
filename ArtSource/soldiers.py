"""Crowd enemies. Every vertex follows exactly one bone so the GPU can pose thousands of them cheaply."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
D1, D2, D3, D4, HAT, STEEL, RED, BONE, GOLD, PURPLE = map(srgb, ('2b2933', '3a3742', '4d4a55', '6a6670', '8a7b62', 'b9b6b2', 'b23428', 'e8dcc4', 'c79a45', '5b3a5e'))


def body(m, cloth, armour, skin, fat=1.0, hat=True, kilt=True):
    m.tube([((0, .84, 0), .15 * fat, .12 * fat, 'Hips'), ((0, 1.04, 0), .13 * fat, .10 * fat, 'Hips')], cloth, sides=7)
    m.tube([((0, 1.00, 0), .135 * fat, .105 * fat, 'Chest'), ((0, 1.24, 0), .175 * fat, .125 * fat, 'Chest'), ((0, 1.40, 0), .13 * fat, .09 * fat, 'Chest')], armour, sides=7)
    if kilt:
        for a in (0, 72, 144, 216, 288):
            y = math.radians(a); c, s = math.cos(y), math.sin(y)
            m.box((s * .16 * fat, .84, c * .14 * fat), (.13 * fat, .22, .03), armour, 'Hips', (0, 0, 0) if a == 0 else (0, a, 0), taper=.8)
    for s, x in (('Left', -1), ('Right', 1)):
        m.tube([((x * .09, .90, 0), .085 * fat, .09 * fat, s + 'UpperLeg'), ((x * .11, .47, .01), .105 * fat, .10 * fat, s + 'UpperLeg')], cloth, sides=6)
        m.tube([((x * .10, .50, .01), .075 * fat, .075 * fat, s + 'LowerLeg'), ((x * .10, .07, 0), .045 * fat, .05 * fat, s + 'LowerLeg')], armour, sides=6)
        m.box((x * .10, .035, .05), (.09 * fat, .07, .22), D1, s + 'Foot', taper=.8)
        m.box((x * .20, 1.37, 0), (.15 * fat, .05, .19 * fat), armour, s + 'UpperArm', (0, 0, x * -14), taper=.8)
        m.tube([((x * .15, 1.35, 0), .065 * fat, .065 * fat, s + 'UpperArm'), ((x * .43, 1.35, 0), .070 * fat, .060 * fat, s + 'UpperArm')], cloth, sides=6)
        m.tube([((x * .40, 1.35, 0), .055 * fat, .055 * fat, s + 'LowerArm'), ((x * .70, 1.35, 0), .042 * fat, .042 * fat, s + 'LowerArm')], armour, sides=6)
    m.ball((0, 1.57, .01), (.085, .105, .095), skin, 'Head', 7, 4)
    if hat: m.tube([((0, 1.585, 0), .285, .285, 'Head'), ((0, 1.60, 0), .275, .275, 'Head'), ((0, 1.76, 0), .015, .015, 'Head')], HAT, sides=10)


def wring(y, r): return ((.9, .6 + y, 0), r, r, 'Weapon')


def ashigaru(m):
    body(m, D2, D1, D1)
    m.tube([wring(-.75, .016), wring(1.15, .016)], D3, sides=5)
    m.tube([wring(1.12, .035), wring(1.22, .042), wring(1.50, .003)], STEEL, sides=4)
    m.box((0, 1.12, -.13), (.05, .10, .04), RED, 'Chest')


def parasol(m):
    body(m, PURPLE, D1, D1, hat=False)
    m.ball((0, 1.60, -.01), (.10, .10, .11), D1, 'Head', 7, 4, lo=0)
    m.tube([wring(-.5, .018), wring(.52, .018)], HAT, sides=5)
    m.tube([wring(.16, .78), wring(.30, .60), wring(.44, .26), wring(.52, .03)], srgb('a5302a'), sides=12)
    m.tube([wring(.38, .37), wring(.42, .33)], BONE, sides=12)
    m.ball((.9, .6 + .47, 0), (.17, .07, .17), BONE, 'Weapon', 8, 4); m.ball((.9, .6 + .52, 0), (.08, .05, .08), srgb('1b1820'), 'Weapon', 7, 4)


def tengu(m):
    body(m, D1, srgb('d8cdb8'), D1, hat=False)
    m.tube([((0, 1.565, .07), .045, .045, 'Head'), ((0, 1.54, .20), .022, .025, 'Head'), ((0, 1.51, .27), .003, .003, 'Head')], RED, sides=5)
    for i in range(4): m.tube([((0, 1.62 - i * .03, -.05), .05, .05, 'Head'), ((0, 1.72 - i * .07, -.20 - i * .02), .004, .004, 'Head')], RED if i == 0 else D1, sides=4)
    for x in (-1, 1):
        for i, (l, up) in enumerate(((.95, .42), (.88, .16), (.72, -.10), (.52, -.32))):
            m.sheet([[(x * .08, 1.32 - i * .06, -.12), (x * .10, 1.22 - i * .06, -.13)], [(x * l * .55, 1.30 + up * .8, -.24), (x * l * .55, 1.14 + up * .8, -.25)], [(x * l, 1.26 + up, -.34), (x * l * .97, 1.20 + up, -.34)]], D1 if i % 2 else D2, 'Chest', .02)
    pts = [(-.62, -.16), (-.46, .02), (-.2, .10), (0, .07), (.2, .10), (.46, .02), (.62, -.16)]
    m.tube([((.9 + a, .6 + b, 0), .018, .018, 'Weapon') for a, b in pts], GOLD, sides=5)
    m.tube([((.28, .6 - .16, 0), .004, .004, 'Weapon'), ((1.52, .6 - .16, 0), .004, .004, 'Weapon')], BONE, sides=3)


def oni(m):
    body(m, D2, D3, BONE, fat=1.45, hat=False)
    m.ball((0, 1.60, -.02), (.13, .13, .12), srgb('d9d4cc'), 'Head', 8, 4, lo=-20)
    for x in (-1, 1):
        m.tube([((x * .06, 1.66, .05), .030, .030, 'Head'), ((x * .13, 1.78, .08), .022, .022, 'Head'), ((x * .12, 1.92, .05), .003, .003, 'Head')], GOLD, sides=5)
        m.ball((x * .035, 1.58, .10), (.018, .012, .01), RED, 'Head', 5, 3)
        m.tube([((x * .03, 1.50, .10), .010, .010, 'Head'), ((x * .035, 1.55, .115), .002, .002, 'Head')], BONE, sides=4)
    m.tube([((0, .98, 0), .215, .175, 'Hips'), ((0, 1.05, 0), .215, .175, 'Hips')], RED, sides=8)
    m.tube([wring(-.35, .03), wring(.1, .035), wring(.30, .085), wring(.95, .125), wring(1.05, .10)], srgb('5a4632'), sides=8)
    for i in range(3):
        for k in range(6):
            a = 2 * math.pi * (k + i * .5) / 6; r = .10 + i * .012
            m.ball((.9 + math.cos(a) * r, .6 + .45 + i * .2, math.sin(a) * r), .028, D4, 'Weapon', 5, 3)


def general(m):
    """Marked officer: horned kabuto with a gold crescent, layered plates, torn cape, two war banners and a naginata."""
    VER, VER2, CLOTH = srgb('c23b28'), srgb('8f2a22'), srgb('26222d')
    body(m, VER2, D1, D1, fat=1.22, hat=False, kilt=False)
    m.tube([((0, .97, 0), .20, .16, 'Hips'), ((0, 1.05, 0), .20, .16, 'Hips')], GOLD, sides=8)
    for i in range(3): m.box((0, 1.13 + i * .085, .125 + i * .008), (.28 + i * .03, .07, .06), VER if i % 2 == 0 else D1, 'Chest', (8, 0, 0), taper=1.06)      # breast lames
    m.box((0, 1.37, .115), (.20, .05, .05), GOLD, 'Chest')
    for row in range(3):      # skirt of three overlapping rows
        for k in range(8):
            a = 2 * math.pi * (k + .5) / 8; c, s = math.cos(a), math.sin(a); r = .205 + .035 * row
            m.box((s * r, .93 - .115 * row, c * r * .86), (.155 + .012 * row, .125, .025), (VER, D1, VER)[row], 'Hips', (-9, math.degrees(a), 0), taper=.86)
    for s, x in (('Left', -1), ('Right', 1)):
        for i in range(5): m.box((x * (.175 + .068 * i), 1.445 - .006 * i, 0), (.086, .034, .29 + .028 * i), (D1, VER, D1, VER, GOLD)[i], s + 'UpperArm', (0, 0, x * 13), taper=.94)      # sode, one lame over the next
        m.box((x * .55, 1.40, 0), (.24, .03, .13), VER, s + 'LowerArm'); m.box((x * .10, .30, .085), (.12, .30, .04), VER, s + 'LowerLeg', taper=1.15); m.box((x * .10, .49, .085), (.15, .09, .05), GOLD, s + 'LowerLeg')
        m.tube([((x * .13, 1.70, .02), .050, .044, 'Head'), ((x * .33, 1.80, .02), .050, .042, 'Head'), ((x * .49, 2.03, -.02), .038, .032, 'Head'), ((x * .50, 2.26, -.08), .022, .020, 'Head'), ((x * .43, 2.47, -.16), .003, .003, 'Head')], D1, sides=6)      # horns
        m.ball((x * .042, 1.585, .098), (.022, .011, .012), srgb('ffd27a', .2), 'Head', 6, 3); m.tube([((x * .012, 1.545, .118), .016, .012, 'Head'), ((x * .085, 1.515, .110), .012, .010, 'Head'), ((x * .125, 1.455, .085), .002, .002, 'Head')], BONE, sides=4)      # eyes, moustache
        m.tube([((x * .035, 1.500, .108), .009, .009, 'Head'), ((x * .038, 1.535, .122), .002, .002, 'Head')], BONE, sides=4)
        m.box((x * .175, 1.63, .06), (.035, .10, .09), VER, 'Head', (0, x * 28, x * -18))      # turned-back brim
    m.ball((0, 1.535, .035), (.082, .078, .085), VER, 'Head', 8, 4)      # war mask
    m.ball((0, 1.625, -.01), (.150, .165, .165), D1, 'Head', 10, 5, lo=0); m.tube([((0, 1.632, .135), .165, .022, 'Head'), ((0, 1.655, .135), .150, .020, 'Head')], GOLD, sides=8); m.ball((0, 1.80, -.01), (.030, .035, .030), GOLD, 'Head', 6, 3)
    for row in range(3):      # neck guard, flaring
        for k in range(7):
            a = math.radians(78 + 204 * k / 6); r = .165 + .045 * row; m.box((math.sin(a) * r, 1.585 - .060 * row, math.cos(a) * r - .01), (.115 + .022 * row, .075, .022), D1 if row % 2 == 0 else VER, 'Head', (-26, math.degrees(a), 0), taper=.84)
    n = 12; pts = [(math.sin(t) * .30, 1.915 - math.cos(t) * .235, .150 + .02 * math.cos(t)) for t in (math.radians(-142 + 284 * i / n) for i in range(n + 1))]
    m.tube([(p, .058 * math.sin(math.pi * i / n) + .004, .016, 'Head') for i, p in enumerate(pts)], GOLD, sides=5)      # crescent
    rows, bones = [], ['Chest', 'Chest', 'Hips', 'Hips', 'Hips', 'Hips']
    for i, (y, z, w) in enumerate(((1.40, -.13, .19), (1.18, -.20, .27), (.92, -.27, .33), (.64, -.36, .39), (.36, -.45, .45), (.12, -.52, .49))):
        rows.append([(-w + 2 * w * k / 8, y + (0 if i < 5 else (.20, -.04, .16, -.02, .22, .02, .13, -.05, .18)[k]), z - .035 * math.cos(k * 1.7 + i * .5) - .05 * (1 - (k / 4 - 1) ** 2)) for k in range(9)])
    m.sheet(rows, CLOTH, bones, .014); m.tube([((-.20, 1.41, -.06), .035, .035, 'Chest'), ((0, 1.44, -.13), .045, .045, 'Chest'), ((.20, 1.41, -.06), .035, .035, 'Chest')], VER, sides=5)
    for x in (-1, 1):      # banners
        a, b = (x * .10, 1.12, -.17), (x * .36, 2.62, -.33); m.tube([(a, .014, .014, 'Chest'), (b, .010, .010, 'Chest')], D1, sides=5); at = lambda t: [p + (q - p) * t for p, q in zip(a, b)]
        g = []
        for i in range(6):
            p = at(.985 - i * .115); g.append([(p[0] + x * (.02 + .115 * k), p[1] - (0 if i < 5 else (.02, .13, .03, .16)[k]) + .02 * k, p[2] + .035 * math.sin(i * .9 + k * .8)) for k in range(4)])
        m.sheet(g, VER, 'Chest', .012); p = at(.985); m.tube([(p, .010, .010, 'Chest'), ((p[0] + x * .38, p[1] + .07, p[2]), .008, .008, 'Chest')], D1, sides=4)
        c = at(.72); m.ball((c[0] + x * .19, c[1] + .03, c[2]), (.115, .115, .035), BONE, 'Chest', 10, 4)      # moon crest
    m.tube([wring(-.92, .004), wring(-.80, .022), wring(-.74, .018), wring(1.02, .018)], srgb('3a2226'), sides=6); m.tube([wring(-.05, .022), wring(.10, .022)], VER, sides=6); m.tube([wring(.99, .036), wring(1.05, .040), wring(1.09, .022)], GOLD, sides=8)
    m.tube([((.9 + x, .6 + y, 0), w, t, 'Weapon') for x, y, w, t in ((0, 1.08, .030, .014), (.012, 1.25, .048, .013), (.022, 1.45, .056, .012), (.010, 1.65, .050, .010), (-.035, 1.82, .032, .008), (-.105, 1.97, .003, .003))], STEEL, sides=6)      # long curved blade
    for k in range(3): m.tube([((.9, .6 + .98, 0), .012, .012, 'Weapon'), ((.9 + (k - 1) * .05, .6 + .84, .05), .020, .020, 'Weapon'), ((.9 + (k - 1) * .08, .6 + .68, .06), .003, .003, 'Weapon')], VER, sides=4)


def charge(brush):
    """Low lunging run, blade first."""
    def fn(t):
        a = 2 * math.pi * t; p = dict(DEFAULT)
        def foot(ph, x):
            c, s = math.cos(a + ph), math.sin(a + ph); up = max(0.0, -s)
            return (x, up * .30, c * .46 - .04), (46 * max(0, -c) * (up + .3) - 16 * max(0, c), 0)
        p['lf'], p['lfr'] = foot(0, -.13); p['rf'], p['rfr'] = foot(math.pi, .13)
        p.update(hips=(0, -.20 + .05 * math.cos(2 * a), .06), hr=(20, 10 * math.cos(a), 0), spine=(22, 8 - 8 * math.cos(a), 0), head=(-14, 0, 0), **brush); return p
    return fn


def march(lean, brush):
    def fn(t):
        a = 2 * math.pi * t; p = dict(DEFAULT)
        def foot(ph, x):
            c, s = math.cos(a + ph), math.sin(a + ph); up = max(0.0, -s)
            return (x, up * .18, c * .30), (30 * max(0, -c) * (up + .3) - 14 * max(0, c), 0)
        p['lf'], p['lfr'] = foot(0, -.12); p['rf'], p['rfr'] = foot(math.pi, .12)
        p.update(hips=(0, -.09 + .03 * math.cos(2 * a), 0), hr=(lean, 6 * math.cos(a), 0), spine=(lean, -8 * math.cos(a), 0), **brush); return p
    return fn


HOLD = dict(tw=1.0, grip=.40, bg=(38, .30, 1.02), ba=(-12, 12))
READY = dict(hips=(0, -.12, 0), hr=(4, 28, 0), spine=(6, 6, 0), lf=(-.16, 0, .24), rf=(.18, 0, -.22), rfr=(0, 40), **HOLD)
FLAIL = dict(tw=0.0, bg=(80, .50, 1.35), ba=(60, 30))


def flail(t):
    a = 2 * math.pi * t; p = dict(DEFAULT)
    p.update(hips=(0, 0, 0), hr=(-20, 0, 0), spine=(-24, 10 * math.sin(a), 0), head=(-20, 0, 0), look=0.0, lf=(-.22, .28 + .10 * math.sin(a), .34), rf=(.24, .20 - .10 * math.sin(a), .20), lh=(-.50, 1.45 + .1 * math.cos(a), .18), **FLAIL)
    return p


def idle(t):
    s = math.sin(2 * math.pi * t); return {**DEFAULT, **READY, 'hips': (0, -.12 + .012 * s, 0), 'spine': (6 + 2 * s, 6, 0)}


def clips(kind):
    if kind == 'Oni':
        attack = [(0, READY), (24, dict(hips=(0, -.02, -.05), hr=(-12, 14, 0), spine=(-20, 10, 0), bg=(20, .22, 1.70), ba=(175, 50), tw=.8)), (29, dict(hips=(0, -.36, .14), hr=(22, 0, 0), spine=(34, 0, 0), bg=(0, .50, .72), ba=(0, -30), lf=(-.24, 0, .40)), 'in'), (48, dict(hips=(0, -.37, .14))), (62, READY)]; marks = [24, 29, 62]
        brush = dict(tw=0.0, bg=(70, .36, 1.0), ba=(160, 40))
    elif kind == 'Tengu':
        aimp = dict(bg=(-6, .58, 1.34), ba=(0, 2), tw=0.0, hr=(0, 60, 0), spine=(0, 20, 0), lh=(.05, 1.38, .10))
        attack = [(0, READY), (10, dict(aimp, lh=(.02, 1.38, .46))), (24, aimp), (26, dict(aimp, lh=(.16, 1.40, -.08)), 'out'), (40, aimp), (52, dict(READY))]; marks = [24, 26, 52]
        brush = dict(tw=0.0, bg=(60, .36, 1.0), ba=(20, 40))
    elif kind == 'Parasol':
        attack = [(0, READY), (20, dict(hips=(0, -.20, -.12), hr=(-6, 34, 0), spine=(-8, 16, 0), bg=(30, .26, 1.20), ba=(-4, 34))), (24, dict(hips=(0, -.22, .18), hr=(16, 0, 0), spine=(18, 0, 0), bg=(8, .52, 1.10), ba=(0, -4), lf=(-.16, 0, .46)), 'in'), (36, dict(hips=(0, -.22, .18))), (48, READY)]; marks = [20, 24, 48]
        brush = dict(tw=1.0, grip=.40, bg=(24, .36, 1.08), ba=(0, 6))
    elif kind == 'General':
        attack = [(0, READY), (10, dict(hips=(0, -.12, -.03), hr=(2, 44, 0), spine=(0, 20, 0), bg=(78, .32, 1.16), ba=(100, 24))), (24, dict(hips=(0, -.20, -.12), hr=(-2, 58, 0), spine=(-2, 34, 0), bg=(100, .34, 1.24), ba=(152, 10), lf=(-.18, 0, .22), rf=(.26, 0, -.40))),
                  (26, dict(hips=(0, -.22, .04), hr=(6, 18, 0), spine=(8, 4, 0), bg=(30, .52, 1.16), ba=(48, 0), tw=.8), 'in'), (29, dict(hips=(0, -.28, .16), hr=(10, -30, 0), spine=(14, -28, 0), bg=(-28, .50, 1.02), ba=(-84, -5), tw=0.0, lh=(-.52, 1.02, -.10), lf=(-.22, 0, .50)), 'lin'),
                  (42, dict(hips=(0, -.29, .15), hr=(10, -36, 0), ba=(-104, -8), bg=(-36, .46, .98))), (58, READY)]; marks = [24, 29, 58]
        brush = dict(tw=1.0, grip=.40, bg=(42, .32, 1.02), ba=(-16, 38))
    else:
        attack = [(0, READY), (18, dict(hips=(0, -.16, -.10), hr=(0, 46, 0), spine=(4, 24, 0), bg=(84, .30, 1.08), ba=(2, 0), rf=(.18, 0, -.34))), (22, dict(hips=(0, -.22, .16), hr=(14, 0, 0), spine=(18, -10, 0), bg=(8, .56, 1.08), ba=(0, -3), lf=(-.14, 0, .48)), 'in'), (32, dict(hips=(0, -.22, .15))), (44, READY)]; marks = [18, 22, 44]
        brush = dict(tw=1.0, grip=.40, bg=(40, .32, 1.02), ba=(-6, 26))
    own = kind in ('Parasol', 'General'); rd = dict(READY, **brush) if own else READY
    attack[0] = (0, rd); attack[-1] = (attack[-1][0], rd)
    return [
        dict(name='Idle', len=30, loop=True, fn=(lambda t: {**idle(t), **(brush if own else {})})),
        dict(name='March', len=20, loop=True, fn=march(6, brush)),
        dict(name='Attack', len=marks[2], keys=attack, marks=marks),
        dict(name='Stagger', len=18, marks=[], keys=[(0, dict(READY, hr=(-8, 0, 0), spine=(-14, -16, 6))), (4, dict(hips=(0, -.16, -.16), hr=(-14, -12, 0), spine=(-26, -20, 10), head=(-18, 0, 10), rf=(.18, 0, -.46), tw=0.0, bg=(70, .46, 1.25), ba=(40, 50)), 'out'), (18, READY)]),
        dict(name='Air', len=16, loop=True, fn=flail),
        dict(name='Down', len=2, marks=[], keys=[(0, dict(DEFAULT, tilt=-86.0, lift=.16, hips=(0, 0, 0), look=0.0, lf=(-.18, .02, .06), rf=(.20, .10, .10), lh=(-.55, 1.20, .02), tw=0.0, bg=(90, .60, 1.2), ba=(80, 0))), (2, {})]),
        dict(name='GetUp', len=20, marks=[], keys=[(0, dict(DEFAULT, tilt=-86.0, lift=.16, hips=(0, 0, 0), look=0.0, lf=(-.18, .02, .06), rf=(.20, .10, .10), lh=(-.55, 1.20, .02), tw=0.0, bg=(90, .60, 1.2), ba=(80, 0))), (12, dict(tilt=-10.0, lift=0.0, hips=(0, -.44, -.05), hr=(20, 0, 0), spine=(26, 0, 0), lf=(-.18, 0, .20), rf=(.18, 0, -.20), lh=(-.30, .50, .30), bg=(50, .4, .7), ba=(20, 50))), (20, dict(READY, tilt=0.0, look=1.0))]),
    ] + ([
        dict(name='Point', len=30, marks=[], keys=[(0, rd), (8, dict(hips=(0, -.08, -.06), hr=(-4, 26, 0), spine=(-8, 14, 0), tw=0.0, bg=(46, .34, 1.56), ba=(40, 72), lh=(-.26, .98, .06))), (13, dict(hips=(0, -.16, .12), hr=(6, 8, 0), spine=(6, 2, 0), bg=(8, .60, 1.38), ba=(0, 4), lf=(-.18, 0, .42), rf=(.20, 0, -.30), lh=(-.34, .98, -.02)), 'in'), (30, dict(hips=(0, -.17, .12)))]),
        dict(name='Charge', len=16, loop=True, marks=[], fn=charge(dict(tw=1.0, grip=.46, bg=(34, .36, .98), ba=(-3, 3)))),
    ] if kind == 'General' else [])


out = sys.argv[sys.argv.index('--preview') + 1] if '--preview' in sys.argv else None
kind = sys.argv[sys.argv.index('--kind') + 1]
reset(); rig = Rig(1.0, 1.15 if kind == 'Oni' else 1.0); m = Mesh()
dict(Ashigaru=ashigaru, Parasol=parasol, Tengu=tengu, Oni=oni, General=general)[kind](m)
ob = m.build(kind, rig); table = rig.animate(clips(kind)); export(kind, [rig.ob, ob], table)
if out:
    T = {c['name']: c['start'] for c in table}; mk = table[2]['marks']
    if kind == 'General':
        A = T['Attack']; preview(f'{out}/s_General.png', [T['Idle'], T['March'], A + 10, A + 24, A + 26, A + 29, A + 42, T['Stagger'] + 4, T['Air'], T['Down'], T['GetUp'] + 12, T['Point'] + 8, T['Point'] + 20, T['Charge'], T['Charge'] + 4, T['Charge'] + 8], target=(0, 1.15, 0), dist=6.2, cols=8, size=300)
        for i, y in enumerate((180, 270, 215, 20)): preview(f'{out}/_g{i}.png', [T['Idle']], target=(0, 1.3, 0), dist=5.6, yaw=y, pitch=8, size=560, cols=1)
        import subprocess; subprocess.run(['ffmpeg', '-y', '-loglevel', 'error'] + sum((['-i', f'{out}/_g{i}.png'] for i in range(4)), []) + ['-filter_complex', 'hstack=inputs=4', '-frames:v', '1', f'{out}/general.png']); [os.remove(f'{out}/_g{i}.png') for i in range(4)]; sys.exit()
    preview(f'{out}/s_{kind}.png', [T['Idle'], T['March'], T['Attack'] + mk[0], T['Attack'] + mk[1], T['Stagger'] + 4, T['Air'], T['Down'], T['GetUp'] + 12], cols=8, size=240)
