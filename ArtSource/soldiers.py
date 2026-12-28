"""Crowd enemies. Every vertex follows exactly one bone so the GPU can pose thousands of them cheaply."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
import army, tripo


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


def hover(turns, up, lean, sway):
    """The umbrella spirit in the air: bobs, sways and lets its tassel trail."""
    def fn(t):
        a = 2 * math.pi * t; return dict(DEFAULT, hips=(sway * .4 * math.sin(a), up + .07 * math.sin(a), 0), hr=(lean + 3 * math.cos(a), 360 * turns * t, sway * 60 * math.sin(a)), spine=(lean * .6 - 4 * math.cos(a), 0, sway * 40 * math.sin(a - .8)), look=0.0)
    return fn


def spirit():
    still = dict(hips=(0, .06, 0), hr=(-14, 0, 0), spine=(-14, 0, 0), look=0.0); flat = dict(DEFAULT, hips=(0, -.42, 0), hr=(-62, 20, 24), spine=(-16, 0, 0), look=0.0)
    return [
        dict(name='Idle', len=40, loop=True, fn=hover(0, .06, -17, .06)), dict(name='March', len=30, loop=True, fn=hover(0, .10, -15, .12)),
        dict(name='Attack', len=48, marks=[20, 24, 48], keys=[(0, still), (20, dict(hips=(0, .34, -.30), hr=(-34, 0, 0), spine=(-16, 0, 0))), (24, dict(hips=(0, -.02, .46), hr=(62, 0, 0), spine=(24, 0, 0)), 'in'), (36, dict(hips=(0, -.06, .46), hr=(58, 0, 0), spine=(18, 0, 0))), (48, still)]),
        dict(name='Stagger', len=18, marks=[], keys=[(0, still), (4, dict(hips=(0, .10, -.22), hr=(-30, 24, 16), spine=(-18, 10, 8)), 'out'), (18, still)]), dict(name='Air', len=16, loop=True, fn=hover(1, .05, -24, .10)),
        dict(name='Down', len=2, marks=[], keys=[(0, flat), (2, {})]), dict(name='GetUp', len=20, marks=[], keys=[(0, flat), (12, dict(hips=(0, .16, 0), hr=(10, 0, -8), spine=(6, 0, 0))), (20, still)]),
    ]


def clips(kind):
    if kind == 'Parasol': return spirit()
    if kind == 'Oni':
        attack = [(0, READY), (24, dict(hips=(0, -.02, -.05), hr=(-12, 14, 0), spine=(-20, 10, 0), bg=(20, .22, 1.70), ba=(175, 50), tw=.8)), (29, dict(hips=(0, -.36, .14), hr=(22, 0, 0), spine=(34, 0, 0), bg=(0, .50, .72), ba=(0, -30), lf=(-.24, 0, .40)), 'in'), (48, dict(hips=(0, -.37, .14))), (62, READY)]; marks = [24, 29, 62]
        brush = dict(tw=0.0, bg=(70, .36, 1.0), ba=(160, 40))
    elif kind == 'Tengu':
        aimp = dict(bg=(-6, .58, 1.34), ba=(0, 2), tw=0.0, hr=(0, 60, 0), spine=(0, 20, 0), lh=(.05, 1.38, .10))
        attack = [(0, READY), (10, dict(aimp, lh=(.02, 1.38, .46))), (24, aimp), (26, dict(aimp, lh=(.16, 1.40, -.08)), 'out'), (40, aimp), (52, dict(READY))]; marks = [24, 26, 52]
        brush = dict(tw=0.0, bg=(60, .36, 1.0), ba=(20, 40))
    elif kind == 'General':
        attack = [(0, READY), (10, dict(hips=(0, -.12, -.03), hr=(2, 44, 0), spine=(0, 20, 0), bg=(78, .32, 1.16), ba=(100, 24))), (24, dict(hips=(0, -.20, -.12), hr=(-2, 58, 0), spine=(-2, 34, 0), bg=(100, .34, 1.24), ba=(152, 10), lf=(-.18, 0, .22), rf=(.26, 0, -.40))),
                  (26, dict(hips=(0, -.22, .04), hr=(6, 18, 0), spine=(8, 4, 0), bg=(30, .52, 1.16), ba=(48, 0), tw=.8), 'in'), (29, dict(hips=(0, -.28, .16), hr=(10, -30, 0), spine=(14, -28, 0), bg=(-28, .50, 1.02), ba=(-84, -5), tw=0.0, lh=(-.52, 1.02, -.10), lf=(-.22, 0, .50)), 'lin'),
                  (42, dict(hips=(0, -.29, .15), hr=(10, -36, 0), ba=(-104, -8), bg=(-36, .46, .98))), (58, READY)]; marks = [24, 29, 58]
        brush = dict(tw=1.0, grip=.40, bg=(42, .32, 1.02), ba=(-16, 38))
    else:
        attack = [(0, READY), (18, dict(hips=(0, -.16, -.10), hr=(0, 46, 0), spine=(4, 24, 0), bg=(84, .30, 1.08), ba=(2, 0), rf=(.18, 0, -.34))), (22, dict(hips=(0, -.22, .16), hr=(14, 0, 0), spine=(18, -10, 0), bg=(8, .56, 1.08), ba=(0, -3), lf=(-.14, 0, .48)), 'in'), (32, dict(hips=(0, -.22, .15))), (44, READY)]; marks = [18, 22, 44]
        brush = dict(tw=1.0, grip=.40, bg=(40, .32, 1.02), ba=(-6, 26))
    own = kind == 'General'; rd = dict(READY, **brush) if own else READY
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
reset(); rig = Rig(1.0, 1.15 if kind == 'Oni' else 1.0)
ob = tripo.join(kind, army.MODELS[kind](rig)); table = rig.animate(clips(kind)); export(kind, [rig.ob, ob], table)
if out:
    T = {c['name']: c['start'] for c in table}; mk = table[2]['marks']
    if kind == 'General':
        A = T['Attack']; preview(f'{out}/s_General.png', [T['Idle'], T['March'], A + 10, A + 24, A + 26, A + 29, A + 42, T['Stagger'] + 4, T['Air'], T['Down'], T['GetUp'] + 12, T['Point'] + 8, T['Point'] + 20, T['Charge'], T['Charge'] + 4, T['Charge'] + 8], target=(0, 1.15, 0), dist=6.2, cols=8, size=300)
        for i, y in enumerate((180, 270, 215, 20)): preview(f'{out}/_g{i}.png', [T['Idle']], target=(0, 1.3, 0), dist=5.6, yaw=y, pitch=8, size=560, cols=1)
        import subprocess; subprocess.run(['ffmpeg', '-y', '-loglevel', 'error'] + sum((['-i', f'{out}/_g{i}.png'] for i in range(4)), []) + ['-filter_complex', 'hstack=inputs=4', '-frames:v', '1', f'{out}/general.png']); [os.remove(f'{out}/_g{i}.png') for i in range(4)]; sys.exit()
    preview(f'{out}/s_{kind}.png', [T['Idle'], T['March'], T['Attack'] + mk[0], T['Attack'] + mk[1], T['Stagger'] + 4, T['Air'], T['Down'], T['GetUp'] + 12], cols=8, size=240)
