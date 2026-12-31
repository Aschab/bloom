"""Every clip Sumi has. `posed` are drawn by hand as key poses, the rest is captured movement (mocap.py) cut, turned and mirrored.
A strike clip is named after its phrase: RYB is red, yellow, blue. marks: where the swing starts, where it ends, where the clip ends. The game stretches the clip so the swing matches the hit window."""
import math
from bloomrig import DEFAULT
import mocap

A = dict(hips=(0, -.12, 0), lf=(-.20, 0, .26), rf=(.22, 0, -.24), tw=1.0, lfr=(0, 0), rfr=(0, 38))


def surf(t):
    s, c = math.sin(2 * math.pi * t), math.cos(2 * math.pi * t); p = dict(DEFAULT)
    p.update(hips=(0, -.24 + .02 * s, 0), hr=(8, 72, 4 * s), spine=(14, -26, 3 * c), lift=.10, lf=(-.0, .05, .34), rf=(.02, .05, -.36), lfr=(0, 34), rfr=(0, 40), held=0.0, bp=(0, .02, -.10), ba=(0, 3 + 1.5 * s), lh=(-.50, 1.22 + .05 * c, .34), rh=(.42, 1.26 - .05 * c, -.42))
    return p


def fall(t):
    s = math.sin(2 * math.pi * t); p = dict(DEFAULT)
    p.update(hips=(0, 0, 0), hr=(8, 10, 0), spine=(8, 0, 0), lf=(-.13, .16, .14), rf=(.12, .02, -.16), lfr=(30, 0), rfr=(40, 0), lh=(-.48, 1.32 + .03 * s, .02), bg=(85, .46, 1.18 + .02 * s), ba=(140, 20))
    return p


AWAY = dict(held=0.0, bp=(0, -3, 0), tw=0.0)      # before she has her brush


def calm(t):
    s = math.sin(2 * math.pi * t); p = dict(DEFAULT)
    p.update(AWAY, hips=(.008 * s, -.022 + .005 * s, 0), hr=(0, 4, 0), spine=(3 - 1.2 * s, -4, 0), head=(6 - s, 0, 0), lf=(-.085, 0, .035), rf=(.095, 0, -.045), lfr=(0, -10), rfr=(0, 16), lh=(-.235, .835 + .008 * s, .055), rh=(.235, .835 + .008 * s, .045))
    return p


GUARD = dict(A, hr=(4, 26, 0), spine=(6, 14, 0), bg=(55, .36, 1.0), ba=(120, -10))
OUT = dict(hips=(0, -.07, 0), hr=(0, 18, 0), spine=(4, 4, 0), lf=(-.17, 0, .14), rf=(.17, 0, -.12), tw=0.0, bg=(70, .36, .93), ba=(140, -28), spin=0.0, lift=0.0, tilt=0.0, held=1.0)
def atk(name, keys, marks, **k): return dict(name=name, len=keys[-1][0], keys=keys, marks=marks, **k)

posed = [
    dict(name='Surf', len=30, loop=True, fn=surf),
    dict(name='Fall', len=20, loop=True, fn=fall),
    atk('Jump', [(0, dict(hips=(0, -.22, 0), spine=(18, 0, 0), bg=(80, .4, .8))), (4, dict(hips=(0, .04, 0), spine=(-6, 0, 0), hr=(4, 10, 0), lf=(-.10, .24, .16), rf=(.11, -.02, -.12), rfr=(50, 0), lh=(-.40, 1.45, .10), bg=(80, .44, 1.2), ba=(150, -10)), 'out'), (14, dict(lf=(-.13, .16, .14), rf=(.12, .02, -.16), lh=(-.48, 1.32, .02), bg=(85, .46, 1.18), ba=(140, 20)))], []),
    atk('Land', [(0, dict(hips=(0, -.30, 0), hr=(10, 14, 0), spine=(26, 0, 0), lf=(-.19, 0, .16), rf=(.20, 0, -.12), lh=(-.42, .80, .20), bg=(85, .44, .78), ba=(140, -12))), (8, OUT)], []),
    atk('Dodge', [(0, dict(hips=(0, -.20, 0), hr=(26, 10, 0), spine=(20, 0, 0), bg=(100, .4, .8), ba=(170, 0))), (3, dict(hips=(0, -.40, .05), hr=(40, 24, 0), spine=(28, 0, 0), lf=(-.12, 0, .46), rf=(.12, .04, -.58), rfr=(50, 0), lh=(-.34, .62, .10), bg=(110, .44, .72), ba=(176, 6)), 'out'), (8, dict(hips=(0, -.36, .02))), (11, dict(OUT, hips=(0, -.14, 0)))], []),
    atk('Death', [(0, dict(hr=(-10, 0, 0), spine=(-16, 0, 0))), (10, dict(hips=(0, -.46, -.05), hr=(6, 0, 0), spine=(20, 0, 0), lf=(-.16, 0, .22), rf=(.16, .02, -.36), rfr=(60, 0), lh=(-.25, .50, .25), bg=(40, .36, .72), ba=(30, 70), tw=0.0)), (24, dict(hips=(0, -.56, 0), hr=(18, 0, 0), spine=(44, 0, 0), head=(50, 0, 0), look=0.0, bg=(20, .34, .66), ba=(10, 78))), (45, dict(spine=(48, 0, 0)))], []),

    # the prologue. Weapon out of sight until she takes it
    dict(name='Calm', len=80, loop=True, fn=calm),
    atk('Reach', [(0, dict(calm(0))), (16, dict(hips=(0, -.03, .02), hr=(2, -6, 0), spine=(6, -10, 0), head=(-8, 0, 0), rh=(.13, 1.16, .34), rf=(.09, 0, -.12))), (30, dict(hips=(0, -.03, .05), hr=(4, -10, 0), spine=(8, -12, 0), head=(-10, 0, 0), rh=(.10, 1.31, .47))), (90, dict(rh=(.10, 1.32, .48), spine=(7, -12, 0)))], []),
    atk('Grasp', [(0, dict(calm(0))), (18, dict(hips=(0, -.04, .06), hr=(6, 0, 0), spine=(10, 0, 0), rh=(.15, 1.20, .50), lh=(.10, .98, .46), lf=(-.12, 0, .20), rf=(.13, 0, -.14))), (25, dict(rh=(.15, 1.17, .52), lh=(.12, .95, .50)))], []),
    atk('Loosen', [(0, dict(hips=(0, -.12, .06), hr=(8, 0, 0), spine=(14, 0, 0), bg=(16, .54, 1.12), ba=(0, -86), tw=1.0, grip=-.24, lf=(-.14, 0, .22), rf=(.15, 0, -.18))), (10, dict(hips=(0, -.02, .02), hr=(-2, 0, 0), spine=(-4, 0, 0), bg=(16, .50, 1.40), ba=(0, -80)), 'out'), (26, dict(bg=(18, .48, 1.42), ba=(0, -74), head=(-6, 0, 0))), (48, dict(OUT, hips=(0, -.05, 0)))], []),
    atk('Dip', [(0, dict(OUT)), (18, dict(hips=(0, -.46, .04), hr=(10, 0, 0), spine=(18, -4, 0), head=(6, 0, 0), lf=(-.13, 0, .30), rf=(.13, .02, -.36), rfr=(62, 0), bg=(22, .44, .70), ba=(2, -24), tw=0.0, lh=(-.20, .62, .30))), (90, dict(hips=(0, -.47, .04), bg=(22, .45, .69)))], []),
    atk('Offer', [(0, dict(OUT)), (16, dict(hips=(0, -.03, 0), hr=(-2, -6, 0), spine=(-6, -6, 0), head=(-16, 0, 0), bg=(24, .42, 1.22), ba=(8, 58), tw=0.0, lh=(-.22, 1.02, .22))), (90, dict(bg=(24, .42, 1.24), ba=(8, 60)))], []),
    atk('Touch', [(0, dict(OUT)), (22, dict(hips=(0, -.44, .02), hr=(8, 10, 0), spine=(12, 6, 0), head=(8, 0, 0), lf=(-.13, 0, .30), rf=(.14, .02, -.34), rfr=(60, 0), bg=(95, .42, .52), ba=(120, 10), tw=0.0, lh=(-.24, .66, .30))), (40, dict(lh=(-.06, .86, .56))), (120, dict(lh=(-.05, .87, .57)))], []),

    atk('BRR', [(0, dict(A, hr=(8, -34, 0), spine=(8, -36, 0), bg=(-55, .44, 1.02), ba=(-115, -8))), (5, dict(hr=(2, -46, 0), spine=(2, -44, 4), bg=(-75, .40, 1.2), ba=(-150, 18)), 'out'), (8, dict(hips=(.05, -.18, .10), hr=(6, 26, 0), spine=(8, 34, 0), bg=(45, .50, 1.12), ba=(95, 6), rf=(.24, 0, .10)), 'in'), (10, dict(hr=(4, 40, 0), spine=(4, 40, 0), bg=(70, .42, 1.3), ba=(140, 34))), (13, dict(hips=(-.02, -.26, .16), hr=(14, -26, 0), spine=(16, -34, 6), bg=(-42, .46, .92), ba=(-85, -24), lf=(-.24, 0, .42)), 'in'), (18, dict(bg=(-55, .44, .90), ba=(-110, -26))), (26, OUT)], [5, 13, 26]),
    atk('RYR', [(0, dict(A, hr=(4, 30, 0), spine=(4, 30, 0), bg=(80, .42, 1.05), ba=(120, 0))), (7, dict(hips=(0, -.30, -.04), hr=(10, 60, 0), spine=(10, 46, 0), bg=(100, .42, .92), ba=(165, -8)), 'out'), (10, dict(spin=-150.0, hips=(0, -.20, 0), hr=(8, 20, 0), spine=(4, 10, 0), bg=(70, .54, 1.05), ba=(80, 0), tw=.4), 'in'), (13, dict(spin=-330.0, tw=0.0, hips=(0, -.30, .04), lf=(-.28, 0, .36), rf=(.30, 0, -.34)), 'lin'), (16, dict(spin=-360.0, hips=(-.04, -.38, .06), hr=(12, 26, 0), spine=(6, 24, -8), bg=(78, .62, 1.06), ba=(88, -4), lh=(-.30, .92, -.20), lf=(-.36, 0, .34), rf=(.30, 0, -.36)), 'out'), (24, dict(bg=(82, .60, 1.04), ba=(95, -8))), (36, dict(OUT, spin=-360.0))], [7, 13, 36]),

    atk('BY', [(0, GUARD), (4, dict(hips=(0, -.02, -.05), hr=(-6, 14, 0), spine=(-10, 8, 0), bg=(25, .30, 1.42), ba=(20, 72)), 'out'), (8, dict(hips=(0, -.30, .12), hr=(16, 0, 0), spine=(24, 0, 0), bg=(6, .52, .92), ba=(2, -38), lf=(-.20, 0, .46)), 'in'), (13, dict(hips=(0, -.32, .12))), (20, OUT)], [4, 8, 20]),
    atk('YB', [(0, dict(A, bg=(8, .50, .95), ba=(4, -34), spine=(18, 0, 0))), (5, dict(hips=(0, -.24, .14), hr=(10, 0, 0), spine=(24, 0, 0), bg=(0, .60, .98), ba=(0, -24)), 'out'), (10, dict(hips=(0, -.20, -.18), hr=(-10, 30, 0), spine=(-14, 30, 0), bg=(60, .34, 1.36), ba=(60, 58), rf=(.24, 0, -.40)), 'in'), (15, dict(bg=(66, .34, 1.38), ba=(70, 64))), (22, OUT)], [5, 10, 22]),
    atk('RBY', [(0, GUARD), (6, dict(lift=.50, hips=(0, .02, 0), hr=(-12, 0, 0), spine=(-18, 0, 0), bg=(5, .20, 1.72), ba=(180, 62), lf=(-.14, .20, .06), rf=(.14, .24, -.16), lfr=(30, 0), rfr=(50, 0)), 'out'), (10, dict(lift=0.0, hips=(0, -.42, .06), hr=(20, 0, 0), spine=(32, 0, 0), bg=(0, .44, .86), ba=(0, -62), lf=(-.28, 0, .30), rf=(.28, 0, -.30), lfr=(0, -20), rfr=(0, 30)), 'in'), (18, dict(hips=(0, -.44, .06))), (30, OUT)], [6, 10, 30]),

    atk('B', [(0, GUARD), (3, dict(hips=(0, -.28, -.08), hr=(14, 40, 0), spine=(14, 24, 0), bg=(85, .36, .92), ba=(8, 2)), 'out'), (6, dict(hips=(0, -.36, .14), hr=(28, 12, 0), spine=(22, 6, 0), bg=(16, .60, .98), ba=(0, -3), lf=(-.12, 0, .56), rf=(.14, .03, -.66), rfr=(48, 0), tw=.4), 'in'), (11, dict(hips=(0, -.34, .14))), (18, OUT)], [3, 8, 18]),
    atk('BB', [(0, dict(A, hips=(0, -.28, .05), hr=(20, 10, 0), bg=(-20, .5, .95), ba=(-60, -10))), (4, dict(hr=(18, -40, -8), spine=(14, -34, -8), bg=(-70, .42, .92), ba=(-140, 0)), 'out'), (8, dict(hips=(.10, -.38, .12), hr=(20, 30, 16), spine=(12, 30, 14), bg=(55, .56, .82), ba=(85, -8), lf=(-.30, 0, .10), rf=(.36, 0, .22), tw=.2), 'in'), (13, dict(bg=(72, .54, .84), ba=(118, -4))), (20, OUT)], [4, 9, 20]),
    atk('BBB', [(0, dict(A, hips=(0, -.30, 0), bg=(80, .40, .75), ba=(120, -30))), (4, dict(hips=(0, -.42, 0), hr=(24, 40, 0), spine=(24, 20, 0), bg=(70, .42, .62), ba=(70, -34)), 'out'), (8, dict(lift=.32, hips=(0, .02, .08), hr=(-8, -20, 0), spine=(-16, -20, 0), bg=(-10, .38, 1.62), ba=(-10, 78), lf=(-.10, .22, .18), rf=(.12, .02, -.10), rfr=(50, 0)), 'in'), (14, dict(lift=.26, bg=(-30, .34, 1.66), ba=(-60, 84))), (20, dict(OUT, hips=(0, -.20, 0))), (25, OUT)], [4, 9, 25]),

    atk('AirR', [(0, dict(hr=(-10, 0, 0), spine=(-16, 0, 0), bg=(5, .20, 1.74), ba=(180, 60), tw=1.0, lf=(-.12, .30, .10), rf=(.12, .34, -.10))), (5, dict(hr=(16, 0, 0), spine=(26, 0, 0), bg=(0, .40, .85), ba=(0, -76), lf=(-.14, .34, -.06), rf=(.14, .40, -.20), lfr=(50, 0), rfr=(60, 0)), 'in'), (12, dict(bg=(0, .40, .85))), (16, dict(hips=(0, -.44, 0), hr=(14, 0, 0), spine=(30, 0, 0), lf=(-.28, 0, .28), rf=(.26, 0, -.28), lfr=(0, -14), rfr=(0, 30)), 'out'), (28, OUT)], [5, 12, 28]),
    atk('AirY', [(0, dict(bg=(40, .34, 1.5), ba=(60, 40), tw=0.0, lf=(-.12, .2, .1), rf=(.12, .26, -.1))), (4, dict(bg=(20, .26, 1.66), ba=(120, 14)), 'out'), (12, dict(spin=-720.0, ba=(100, 4), lh=(-.55, 1.35, .05)), 'lin'), (20, dict(OUT, spin=-720.0))], [4, 12, 20]),
    atk('AirB', [(0, dict(hr=(20, 20, 0), bg=(80, .36, 1.1), ba=(10, 0), lf=(-.1, .3, 0), rf=(.1, .3, -.2))), (3, dict(hr=(62, 0, 0), spine=(8, 0, 0), head=(-10, 0, 0), bg=(10, .60, 1.05), ba=(0, -4), lf=(-.08, .62, -.50), rf=(.08, .56, -.56), lfr=(80, 0), rfr=(80, 0), tw=0.0, lh=(-.32, .95, -.32)), 'out'), (10, dict(bg=(10, .60, 1.05))), (18, OUT)], [3, 10, 18]),

    atk('FallY', [(0, dict(bg=(40, .34, 1.5), ba=(60, 40), tw=0.0, lf=(-.12, .2, .1), rf=(.12, .26, -.1))), (4, dict(hr=(30, 0, 0), spine=(24, 0, 0), bg=(0, .44, 1.0), ba=(0, -62), tw=1.0, lf=(-.14, .42, -.20), rf=(.14, .50, -.30), lfr=(60, 0), rfr=(70, 0)), 'out'), (16, dict(spin=-1080.0, ba=(0, -70)), 'lin'), (24, dict(OUT, spin=-1080.0))], [4, 16, 24]),
    atk('FallB', [(0, dict(hr=(-14, 30, 0), spine=(-14, 20, 0), bg=(100, .34, 1.6), ba=(150, 40), lf=(-.1, .3, 0), rf=(.1, .3, -.2))), (4, dict(hr=(-18, 40, 0), bg=(120, .30, 1.7), ba=(170, 50)), 'out'), (9, dict(hr=(48, -10, 0), spine=(20, -20, 0), head=(-14, 0, 0), bg=(-20, .58, .80), ba=(-30, -34), lf=(-.10, .40, -.40), rf=(.12, .16, .10), lfr=(70, 0), rfr=(20, 0)), 'in'), (14, dict(hips=(0, -.34, .10), bg=(-40, .56, .72), ba=(-60, -20), lf=(-.24, 0, .40), rf=(.24, 0, -.44), lfr=(0, 0), rfr=(30, 0))), (26, OUT)], [4, 10, 26]),

    # Black: counter cuts
    atk('KR', [(0, dict(A, hips=(0, -.36, 0), hr=(14, -40, 0), spine=(18, -34, 0), bg=(-70, .40, .78), ba=(-140, -20))), (3, dict(hips=(0, -.40, -.05)), 'out'), (7, dict(hips=(.05, -.30, .18), hr=(4, 24, 0), spine=(-4, 30, -10), bg=(34, .56, 1.32), ba=(48, 34), lf=(-.30, 0, .50), rf=(.26, 0, -.44), tw=.6), 'in'), (15, dict(bg=(40, .56, 1.36), ba=(56, 38))), (24, OUT)], [3, 9, 24]),
    atk('KY', [(0, dict(A, bg=(0, .2, 1.6), ba=(0, -80), lift=.15)), (3, dict(lift=.25), 'out'), (6, dict(lift=0.0, hips=(0, -.44, 0), hr=(14, 0, 0), spine=(26, 0, 0), bg=(0, .30, .92), ba=(0, -84), lf=(-.28, 0, .16), rf=(.28, 0, -.16)), 'in'), (14, dict(hips=(0, -.45, 0))), (22, OUT)], [3, 9, 22]),
    atk('KB', [(0, dict(A, hips=(0, -.40, 0), hr=(20, 60, 0), spine=(18, 34, 0), bg=(110, .36, .85), ba=(178, 0))), (3, dict(hips=(0, -.42, -.05)), 'out'), (6, dict(hips=(0, -.36, .10), hr=(18, -40, 0), spine=(12, -30, 0), bg=(-50, .56, 1.05), ba=(-70, 4), lf=(-.14, 0, .56), rf=(.16, 0, -.60), tw=0.0), 'in'), (14, dict(bg=(-58, .55, 1.05), ba=(-80, 2))), (24, OUT)], [3, 9, 24]),

    # White: large masterstrokes
    atk('WR', [(0, dict(A, hips=(0, -.36, 0), bg=(60, .3, .9))), (5, dict(lift=1.5, hips=(0, .02, 0), hr=(-16, 0, 0), spine=(-26, 0, 0), bg=(5, .20, 1.78), ba=(180, 40), lf=(-.12, .34, -.10), rf=(.12, .40, -.26), lfr=(50, 0), rfr=(60, 0)), 'out'), (9, dict(lift=1.4)), (13, dict(lift=0.0, hips=(0, -.46, .10), hr=(24, 0, 0), spine=(36, 0, 0), bg=(0, .52, .74), ba=(0, -20), lf=(-.32, 0, .34), rf=(.30, 0, -.34), lfr=(0, -18), rfr=(0, 34)), 'in'), (26, dict(hips=(0, -.47, .10))), (36, OUT)], [5, 23, 36]),
    atk('WY', [(0, dict(A, bg=(30, .3, 1.3), ba=(40, 40))), (5, dict(hips=(0, .02, 0), hr=(-6, 0, 0), spine=(-12, 0, 0), bg=(10, .16, 1.76), ba=(90, 20), tw=0.0, lh=(-.42, 1.5, .1), lf=(-.12, 0, .04), rf=(.12, 0, -.04)), 'out'), (23, dict(ba=(810, 24), lift=.3), 'lin'), (28, dict(lift=0.0, hips=(0, -.30, 0), bg=(20, .36, 1.1), ba=(800, -30)), 'in'), (36, dict(OUT, ba=(860, -28)))], [5, 23, 36]),
    atk('WB', [(0, dict(A, hips=(0, -.30, 0), hr=(10, 60, 0), spine=(8, 40, 0), bg=(100, .34, 1.0), ba=(6, 4))), (5, dict(hips=(0, -.38, -.14), bg=(115, .40, 1.0)), 'out'), (9, dict(hips=(0, -.36, .20), hr=(26, 4, 0), spine=(18, 0, 0), bg=(8, .64, 1.05), ba=(0, 0), lf=(-.18, 0, .60), rf=(.18, .02, -.62), rfr=(45, 0)), 'in'), (24, dict(hips=(0, -.34, .20))), (36, OUT)], [5, 23, 36]),
    atk('Ascend', [(0, dict(hips=(0, -.30, 0), spine=(24, 0, 0), bg=(20, .3, .9), ba=(0, 80), tw=1.0)), (12, dict(lift=.7, hips=(0, .02, 0), hr=(-8, 0, 0), spine=(-16, 0, 0), head=(-18, 0, 0), bg=(40, .34, 1.70), ba=(30, 84), tw=0.0, lh=(-.55, 1.42, .05), lf=(-.08, .02, 0), rf=(.08, .10, -.06), lfr=(50, 0), rfr=(55, 0)), 'out'), (30, dict(lift=.75)), (40, OUT)], [12, 30, 40]),

    # The last strokes, one for each way in Bosses.json. They end in a pose and stay there
    atk('LastWind', [(0, dict(A, hips=(0, -.34, -.06), hr=(14, -40, 0), spine=(22, -36, 0), head=(-10, 20, 0), bg=(-72, .38, .82), ba=(-150, -6))), (14, dict(hips=(0, -.40, -.10), hr=(16, -52, 0), spine=(26, -44, 0), bg=(-80, .36, .80), ba=(-162, -8)), 'out'), (19, dict(hips=(0, -.34, .14), hr=(20, 30, 0), spine=(14, 34, 0), head=(0, -20, 0), bg=(50, .62, 1.02), ba=(70, 2), lf=(-.16, 0, .62), rf=(.18, .02, -.62), rfr=(45, 0), tw=.2), 'in'), (26, dict(hips=(0, -.42, .16), hr=(16, 46, 0), spine=(16, 44, 0), head=(16, -40, 0), bg=(100, .64, 1.06), ba=(128, 10), tw=0.0, lh=(-.40, .92, .34)), 'out'), (60, dict(hips=(0, -.43, .16), head=(22, -40, 0)))], [14, 22, 60]),
    atk('LastDusk', [(0, dict(A, hips=(0, -.36, 0), hr=(16, 20, 0), spine=(20, 14, 0), bg=(60, .46, .66), ba=(70, -30))), (12, dict(hips=(0, -.42, 0), bg=(66, .48, .60), ba=(80, -34)), 'out'), (18, dict(hips=(0, -.12, 0), hr=(0, 40, 0), spine=(-4, 30, 0), bg=(74, .56, 1.36), ba=(90, 24), tw=0.0, lh=(-.42, .84, .10)), 'lin'), (24, dict(hips=(0, .01, 0), hr=(-8, 0, 0), spine=(-16, 0, 0), head=(-16, 0, 0), bg=(10, .24, 1.80), ba=(20, 80), lf=(-.12, 0, .10), rf=(.13, 0, -.10)), 'lin'), (30, dict(hr=(-4, -30, 0), spine=(-6, -24, 0), bg=(-40, .46, 1.40), ba=(-80, 24)), 'lin'), (36, dict(hips=(0, -.18, 0), hr=(6, -20, 0), spine=(8, -10, 0), bg=(-20, .50, .92), ba=(-50, -30)), 'lin'), (46, dict(hips=(0, .01, 0), hr=(-4, 14, 0), spine=(-10, 6, 0), head=(-20, 0, 0), bg=(40, .30, 1.78), ba=(24, 74), lh=(-.58, 1.00, .06), lf=(-.11, 0, .10), rf=(.13, 0, -.12)), 'out'), (80, dict(bg=(40, .30, 1.80), ba=(24, 78)))], [12, 36, 80]),
    atk('LastRain', [(0, dict(A, hips=(0, -.40, 0), spine=(20, 0, 0), bg=(40, .34, .86), ba=(40, 30))), (12, dict(lift=1.7, hips=(0, .02, 0), hr=(-14, 0, 0), spine=(-20, 0, 0), head=(18, 0, 0), bg=(4, .26, 1.80), ba=(0, -80), lf=(-.12, .42, -.06), rf=(.13, .50, -.24), lfr=(55, 0), rfr=(65, 0)), 'out'), (18, dict(lift=1.8)), (24, dict(lift=0.0, hips=(0, -.50, .04), hr=(14, 0, 0), spine=(22, 0, 0), head=(14, 0, 0), bg=(6, .46, .92), ba=(0, -86), lf=(-.18, 0, .34), rf=(.15, .02, -.36), lfr=(0, -8), rfr=(62, 0)), 'in'), (40, dict(hips=(0, -.52, .04), hr=(16, 0, 0), spine=(30, 0, 0), head=(34, 0, 0), look=0.0)), (80, dict(spine=(32, 0, 0), head=(38, 0, 0)))], [12, 25, 80]),
    atk('LastThunder', [(0, dict(A, hips=(0, -.30, -.10), hr=(8, 66, 0), spine=(6, 44, 0), head=(0, -60, 0), bg=(112, .36, 1.12), ba=(8, 2))), (16, dict(hips=(0, -.40, -.18), hr=(8, 74, 0), spine=(6, 50, 0), bg=(124, .42, 1.14), ba=(6, 2)), 'out'), (19, dict(hips=(0, -.40, .26), hr=(24, -14, 0), spine=(14, -16, 0), head=(-6, 10, 0), bg=(2, .74, 1.14), ba=(0, 1), tw=0.0, lh=(-.42, 1.18, -.52), lf=(-.18, 0, .72), rf=(.18, .02, -.74), rfr=(45, 0)), 'in'), (60, dict(hips=(0, -.41, .26)))], [16, 20, 60]),
    atk('LastSpring', [(0, dict(A, hips=(0, -.20, 0), hr=(6, 24, 0), spine=(8, 16, 0), bg=(80, .44, .92), ba=(110, -10), tw=0.0, lh=(-.40, .96, .24))), (8, dict(hips=(0, -.02, 0), hr=(-4, 0, 0), spine=(-8, 0, 0), bg=(60, .54, 1.34), ba=(84, 16), lh=(-.56, 1.36, .02), lf=(-.06, 0, .03), rf=(.09, .20, -.14), rfr=(50, 0)), 'out'), (32, dict(spin=-1080.0, bg=(64, .56, 1.40), ba=(90, 20), lift=.12), 'lin'), (44, dict(spin=-1080.0, lift=0.0, hips=(0, -.16, .02), hr=(4, 24, 0), spine=(-8, 14, -6), head=(-14, -14, 0), bg=(104, .54, .92), ba=(138, -18), lh=(-.26, 1.52, .42), lf=(-.10, 0, .24), rf=(.17, .02, -.38), rfr=(48, 0)), 'out'), (90, dict(lh=(-.26, 1.58, .42), head=(-18, -14, 0)))], [8, 34, 90]),
    atk('LastSnow', [(0, dict(A, hips=(0, -.06, 0), hr=(0, 20, 0), spine=(4, 10, 0), bg=(40, .40, .84), ba=(30, -40), lf=(-.12, 0, .12), rf=(.13, 0, -.12))), (18, dict(hips=(0, -.12, -.04), bg=(44, .42, .72), ba=(34, -52)), 'out'), (24, dict(hips=(0, -.02, .06), hr=(-4, -6, 0), spine=(-6, -4, 0), bg=(4, .46, 1.56), ba=(-4, 62), tw=.3), 'in'), (34, dict(bg=(4, .44, 1.60), ba=(-4, 70), tw=0.0, lh=(-.24, .86, .10))), (58, dict(spin=180.0, hips=(0, -.03, 0), hr=(0, 6, 0), spine=(4, 4, 0), head=(16, 0, 0), look=0.0, bg=(82, .34, .90), ba=(120, -46), lh=(-.22, .84, .06), lf=(-.09, 0, .06), rf=(.10, 0, -.05))), (110, dict(spin=180.0, head=(24, 0, 0)))], [18, 25, 110]),
    atk('LastLights', [(0, dict(OUT)), (22, dict(hips=(0, -.50, .04), hr=(12, 0, 0), spine=(24, 0, 0), head=(16, 0, 0), bg=(18, .52, .62), ba=(4, -34), tw=0.0, lh=(-.20, .60, .34), lf=(-.14, 0, .32), rf=(.14, .02, -.36), rfr=(62, 0))), (40, dict(bg=(14, .50, .96), ba=(0, 14), spine=(8, 0, 0), head=(-4, 0, 0), lh=(-.18, .94, .44))), (58, dict(hr=(4, 0, 0), spine=(-8, 0, 0), head=(-26, 0, 0), bg=(14, .44, 1.32), ba=(0, 60), lh=(-.24, 1.26, .42))), (110, dict(bg=(14, .44, 1.36), ba=(0, 66), head=(-30, 0, 0)))], [22, 50, 110]),
    atk('LastTide', [(0, dict(A, hips=(0, -.30, -.08), hr=(10, 60, 0), spine=(14, 44, 0), bg=(130, .46, .70), ba=(172, -26))), (14, dict(hips=(0, -.44, -.14), hr=(14, 74, 0), spine=(20, 52, 0), bg=(140, .50, .58), ba=(182, -30)), 'out'), (24, dict(hips=(0, -.30, .16), hr=(8, 10, 0), spine=(4, 10, 0), bg=(30, .66, .96), ba=(20, -6), tw=.2, lf=(-.20, 0, .52), rf=(.22, .02, -.52), rfr=(40, 0)), 'in'), (32, dict(hips=(0, -.16, .10), hr=(-10, -30, 0), spine=(-20, -26, 0), head=(-10, 30, 0), bg=(-24, .48, 1.66), ba=(-30, 56), tw=0.0, lh=(-.60, 1.10, -.16)), 'out'), (80, dict(hips=(0, -.15, .10), bg=(-28, .46, 1.70), ba=(-34, 62)))], [14, 30, 80]),
]


def ease(u): return u * u * (3 - 2 * u)


def cap(name, take, a, s, e, z, wind=6, swing=0, rec=14, mirror=False, spin=0, lift=0.0, **k):
    """A strike from a take: wind-up from frame a, swing from s to e, rest until z. spin: whole turns added to the swing, in degrees. lift: how high she leaps in it."""
    n = swing or max(8, round(e - s)); total = wind + n + rec
    def fn(rig):
        def at(u):
            f = u * total; v = max(0, min(1, (f - wind) / n)); t = a + (s - a) * ease(f / wind) if f < wind else s + (e - s) * v if f < wind + n else e + (z - e) * ease((f - wind - n) / rec)
            up = max(0, min(1, (f - wind * .3) / (wind * .7 + n * .8))); return mocap.solve(rig, mocap.Pose(take, t, mirror), spin=spin * ease(v) * (-1 if mirror else 1), lift=lift * math.sin(math.pi * up), **k)
        return at
    return dict(name=name, len=total, make=fn, marks=[wind, wind + n, total])


def loop(name, take, frames, at=0.0, **k):
    """at: where in the take the left foot comes down. The clip starts there, and the right foot follows half way: the game times her steps by it."""
    return dict(name=name, len=frames, loop=True, make=lambda rig: lambda u: mocap.solve(rig, mocap.Pose(take, (u + at) % 1 * mocap.length(take)), **k))


def once(name, take, a, z, frames, **k):
    return dict(name=name, len=frames, make=lambda rig: lambda u: mocap.solve(rig, mocap.Pose(take, a + (z - a) * u), **k), marks=[])


H = dict(two=1.0)      # both hands on the brush
captured = [
    loop('Idle', 'IdleSword', 60, blade=(.55, -.35, .75), hold=.6), loop('Walk', 'Walk', 30, .767), loop('Run', 'Run', 18, .875, blade=(.30, -.12, -1)), loop('Sprint', 'Sprint', 15, .85, blade=(.18, .10, -1)), once('Hit', 'HitF', 0, 20, 12),

    cap('R', 'HeavyA', 16, 28, 40, 66, **H), cap('Y', 'LightC', 0, 8, 14, 38), cap('RR', 'HeavyB', 8, 20, 31, 64, **H), cap('YY', 'Fencing', 14, 17, 28, 50),
    cap('RY', 'Fencing', 0, 4, 15, 20), cap('YR', 'Flourish', 30, 35, 49, 80), cap('RB', 'LightA', 0, 7, 17, 36, mirror=True), cap('BR', 'ParryL', 0, 1, 14, 34, **H),

    cap('RRR', 'HeavyC', 0, 10, 35, 60, **H), cap('YYY', 'Fencing', 0, 4, 28, 50, swing=20),
    cap('RRY', 'Flourish', 8, 20, 36, 40), cap('YRR', 'HeavyA', 16, 28, 40, 66, mirror=True, spin=360, swing=14, **H),
    cap('YYR', 'Leaping', 4, 16, 35, 58, mirror=True), cap('YRY', 'LightB', 0, 4, 12, 30, spin=360, swing=12), cap('RYY', 'LightC', 0, 8, 14, 38, mirror=True, lift=.7),
    cap('YYB', 'Twirl', 0, 8, 42, 53, swing=22, spin=720, sink=.12), cap('YBY', 'Stab', 8, 21, 28, 60), cap('BYY', 'Fencing', 0, 4, 15, 20, mirror=True, spin=360, swing=14),
    cap('BBY', 'Stab', 8, 21, 28, 60, mirror=True, sink=.16), cap('BYB', 'LightA', 0, 7, 17, 36, lift=.6, spin=360, swing=14), cap('YBB', 'ParryL', 0, 1, 14, 34, mirror=True, lift=.45, **H),
    cap('BBR', 'HeavyB', 8, 20, 31, 64, mirror=True, spin=360, swing=14, **H), cap('BRB', 'Twirl', 0, 8, 42, 53, mirror=True, lift=.7, swing=20, spin=360), cap('RBB', 'LightB', 0, 4, 12, 30, mirror=True),
    cap('RRB', 'Flourish', 8, 20, 48, 80, mirror=True, swing=20), cap('RBR', 'HeavyC', 0, 10, 35, 60, mirror=True, swing=20, **H),
    cap('RYB', 'Leaping', 4, 16, 35, 58, lift=.5), cap('YRB', 'Flourish', 8, 20, 48, 80, lift=.6, swing=20), cap('YBR', 'HeavyC', 0, 10, 35, 60, lift=.9, swing=20, **H), cap('BRY', 'LightB', 0, 4, 12, 30, mirror=True, spin=720, lift=.8, swing=18), cap('BYR', 'HeavyA', 16, 28, 40, 66, lift=1.1, swing=12, **H),

    # heavy strokes, strokes out of a dodge, and the finishers after a pause
    cap('HY', 'Stab', 8, 21, 28, 60, wind=12, swing=20, sink=.10, **H), cap('HB', 'HeavyA', 16, 28, 40, 66, mirror=True, wind=12, swing=16, sink=.14, **H),
    cap('DashR', 'Twirl', 0, 8, 42, 53, wind=3, swing=12, spin=360, sink=.18), cap('DashY', 'Stab', 14, 21, 28, 60, wind=3, swing=8, lift=.25), cap('DashB', 'ParryL', 0, 1, 14, 34, wind=3, swing=11, sink=.24, **H),
    cap('RestR', 'HeavyC', 0, 10, 35, 60, wind=10, swing=14, lift=1.5, spin=360, **H), cap('RestY', 'LightC', 0, 8, 14, 38, wind=8, swing=24, spin=720), cap('RestB', 'Flourish', 8, 20, 48, 80, wind=8, swing=26, lift=.9, spin=720),
]


def clips(rig): return [dict(c, fn=c['make'](rig)) if 'make' in c else c for c in captured + posed]
