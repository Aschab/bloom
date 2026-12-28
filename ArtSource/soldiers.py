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
    else:
        attack = [(0, READY), (18, dict(hips=(0, -.16, -.10), hr=(0, 46, 0), spine=(4, 24, 0), bg=(84, .30, 1.08), ba=(2, 0), rf=(.18, 0, -.34))), (22, dict(hips=(0, -.22, .16), hr=(14, 0, 0), spine=(18, -10, 0), bg=(8, .56, 1.08), ba=(0, -3), lf=(-.14, 0, .48)), 'in'), (32, dict(hips=(0, -.22, .15))), (44, READY)]; marks = [18, 22, 44]
        brush = dict(tw=1.0, grip=.40, bg=(40, .32, 1.02), ba=(-6, 26))
    rd = dict(READY, **brush) if kind == 'Parasol' else READY
    attack[0] = (0, rd); attack[-1] = (attack[-1][0], rd)
    return [
        dict(name='Idle', len=30, loop=True, fn=(lambda t: {**idle(t), **(brush if kind == 'Parasol' else {})})),
        dict(name='March', len=20, loop=True, fn=march(6, brush)),
        dict(name='Attack', len=marks[2], keys=attack, marks=marks),
        dict(name='Stagger', len=18, marks=[], keys=[(0, dict(READY, hr=(-8, 0, 0), spine=(-14, -16, 6))), (4, dict(hips=(0, -.16, -.16), hr=(-14, -12, 0), spine=(-26, -20, 10), head=(-18, 0, 10), rf=(.18, 0, -.46), tw=0.0, bg=(70, .46, 1.25), ba=(40, 50)), 'out'), (18, READY)]),
        dict(name='Air', len=16, loop=True, fn=flail),
        dict(name='Down', len=2, marks=[], keys=[(0, dict(DEFAULT, tilt=-86.0, lift=.16, hips=(0, 0, 0), look=0.0, lf=(-.18, .02, .06), rf=(.20, .10, .10), lh=(-.55, 1.20, .02), tw=0.0, bg=(90, .60, 1.2), ba=(80, 0))), (2, {})]),
        dict(name='GetUp', len=20, marks=[], keys=[(0, dict(DEFAULT, tilt=-86.0, lift=.16, hips=(0, 0, 0), look=0.0, lf=(-.18, .02, .06), rf=(.20, .10, .10), lh=(-.55, 1.20, .02), tw=0.0, bg=(90, .60, 1.2), ba=(80, 0))), (12, dict(tilt=-10.0, lift=0.0, hips=(0, -.44, -.05), hr=(20, 0, 0), spine=(26, 0, 0), lf=(-.18, 0, .20), rf=(.18, 0, -.20), lh=(-.30, .50, .30), bg=(50, .4, .7), ba=(20, 50))), (20, dict(READY, tilt=0.0, look=1.0))]),
    ]


out = sys.argv[sys.argv.index('--preview') + 1] if '--preview' in sys.argv else None
kind = sys.argv[sys.argv.index('--kind') + 1]
reset(); rig = Rig(1.0, 1.15 if kind == 'Oni' else 1.0); m = Mesh()
dict(Ashigaru=ashigaru, Parasol=parasol, Tengu=tengu, Oni=oni)[kind](m)
ob = m.build(kind, rig); table = rig.animate(clips(kind)); export(kind, [rig.ob, ob], table)
if out:
    T = {c['name']: c['start'] for c in table}; mk = table[2]['marks']
    preview(f'{out}/s_{kind}.png', [T['Idle'], T['March'], T['Attack'] + mk[0], T['Attack'] + mk[1], T['Stagger'] + 4, T['Air'], T['Down'], T['GetUp'] + 12], cols=8, size=240)
