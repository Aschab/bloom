"""Scenery kit, one FBX per prop."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
VERM, DARK, STONE, STONE2, MOSS, BARK, PINE, PINE2, LILY, LILY2, STEM, PAPER, INK, GOLD, BAMB, BAMB2, FOAM, BLUE, LEAF = map(srgb, ('c23b28', '2a2630', '77727a', '5d5962', '8d8f4a', '4a3c38', '3d5146', '56695a', 'd9352a', 'f0644c', '5a7a45', 'f0e4cc', '25202a', 'ffd27a', '6f9a5c', '4d7a4a', 'f4fbff', '2f6fd0', '6da04e'))


def torii(m, r):
    for x in (-1, 1):
        m.tube([((x * 3.0, 0, 0), .42, .42), ((x * 3.0, .5, 0), .40, .40)], DARK, 'x', 10); m.tube([((x * 3.0, .4, 0), .28, .28), ((x * 2.82, 6.2, 0), .24, .24)], VERM, 'x', 10)
    m.box((0, 4.8, 0), (7.2, .38, .30), VERM, 'x'); m.box((0, 5.45, 0), (.5, .95, .22), DARK, 'x')
    pts = [(-4.6, 6.75), (-3, 6.42), (0, 6.30), (3, 6.42), (4.6, 6.75)]
    m.tube([((x, y, 0), .26, .30) for x, y in pts], VERM, 'x', 8); m.tube([((x * 1.03, y + .34, 0), .16, .40) for x, y in pts], DARK, 'x', 8)


def lantern(m, r):
    m.tube([((0, 0, 0), .50, .50), ((0, .22, 0), .44, .44), ((0, .30, 0), .20, .20), ((0, 1.15, 0), .16, .16), ((0, 1.25, 0), .42, .42), ((0, 1.40, 0), .44, .44)], STONE, 'x', 6)
    m.tube([((0, 1.40, 0), .24, .24), ((0, 1.85, 0), .24, .24)], srgb('ffd27a', .3), 'x', 6)
    for k in range(6): a = math.pi * k / 3; m.box((math.cos(a) * .26, 1.62, math.sin(a) * .26), (.07, .46, .07), STONE2, 'x')
    m.tube([((0, 1.82, 0), .62, .62), ((0, 1.92, 0), .58, .58), ((0, 2.18, 0), .16, .16), ((0, 2.30, 0), .12, .12), ((0, 2.46, 0), .02, .02)], STONE2, 'x', 6)


def banner(m, r):
    m.tube([((0, 0, 0), .05, .05), ((0, 5.4, 0), .035, .035)], DARK, 'x', 6); m.tube([((-.05, 5.2, 0), .03, .03), ((1.15, 5.2, 0), .03, .03)], DARK, 'x', 5)
    m.sheet([[(.08 + .52 * k, 5.15 - i * .45, .06 * math.sin(i * .9 + k)) for k in range(3)] for i in range(8)], srgb('35313c'), 'x', .02)
    for k in range(5): a = 2 * math.pi * k / 5; m.ball((.60 + math.cos(a) * .17, 3.75 + math.sin(a) * .17, .03), (.12, .12, .07), PAPER, 'x', 6, 3)


def rock(m, r):
    for i in range(4):
        c = (r.uniform(-.7, .7) * (i > 0), .3, r.uniform(-.6, .6) * (i > 0)); s = 1.0 if i == 0 else r.uniform(.4, .7); n = len(m.v)
        m.ball(c, (1.1 * s, .95 * s, .9 * s), STONE if i % 2 else STONE2, 'x', 8, 5)
        for j in range(n, len(m.v)): m.v[j] *= r.uniform(.86, 1.14); m.c[j] = MOSS if m.v[j].z > .95 * s and r.random() < .8 else m.c[j]


def pine(m, r):
    path = [(0, 0, 0), (.25, 1.3, .1), (-.15, 2.6, .2), (.5, 3.9, 0), (1.1, 4.9, -.2)]
    m.tube([(p, .34 - i * .06, .34 - i * .06) for i, p in enumerate(path)], BARK, 'x', 8)
    for a, b in (((-.1, 2.4, .2), (-1.9, 3.3, .5)), ((.3, 3.4, .1), (2.3, 3.7, .8)), ((.6, 4.1, 0), (-.7, 4.7, -1.1))): m.tube([(a, .15, .15), (b, .05, .05)], BARK, 'x', 6)
    for c, s in (((-1.9, 3.45, .5), 1.15), ((2.3, 3.85, .8), 1.2), ((-.7, 4.85, -1.1), 1.0), ((1.1, 5.2, -.2), 1.45), ((.2, 4.4, .7), .9)):
        m.ball(c, (1.15 * s, .30 * s, 1.0 * s), PINE, 'x', 10, 4); m.ball((c[0] + .1, c[1] + .2 * s, c[2]), (.75 * s, .24 * s, .65 * s), PINE2, 'x', 9, 4)


def lily(m, r):
    """Red spider lily: curled petals and long stamens."""
    h = .62; m.tube([((0, 0, 0), .014, .014), ((.02, h, 0), .010, .010)], STEM, 'x', 4, cap=(False, False))
    for k in range(7):
        a = 2 * math.pi * k / 7; c, s = math.cos(a), math.sin(a)
        prof = [(.01, 0, .012), (.12, .10, .030), (.23, .10, .026), (.27, .01, .006)]
        L = [m.vert((c * d - s * w + .02, h + y, s * d + c * w), LILY if i < 3 else LILY2, 'x') for i, (d, y, w) in enumerate(prof)]
        Q = [m.vert((c * d + s * w + .02, h + y, s * d - c * w), LILY if i < 3 else LILY2, 'x') for i, (d, y, w) in enumerate(prof)]
        for i in range(3): m.f.append((L[i], L[i + 1], Q[i + 1], Q[i]))
        a += .4; c, s = math.cos(a), math.sin(a)
        m.tube([((.02 + c * d, h + y, s * d), .005, .005) for d, y in ((.02, 0), (.20, .20), (.36, .26))], LILY2, 'x', 3)


def bamboo(m, r):
    for i in range(3):
        x, z, h = r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(1.5, 2.6)
        for k in range(4):
            y0, y1 = h * k / 4, h * (k + 1) / 4; m.tube([((x, y0, z), .040, .040), ((x, y0 + .03, z), .032, .032), ((x, y1, z), .032, .032)], BAMB if k % 2 else BAMB2, 'x', 6)
        for k in range(6):
            a, y = r.uniform(0, 6.28), h * r.uniform(.5, 1); c, s = math.cos(a), math.sin(a)
            v = [m.vert(p, LEAF, 'x') for p in ((x, y, z), (x + c * .2 - s * .04, y + .04, z + s * .2 + c * .04), (x + c * .46, y - .12, z + s * .46), (x + c * .2 + s * .04, y + .04, z + s * .2 - c * .04))]; m.f.append(tuple(v))


def wave(m, r):
    """Curled wave crest."""
    for j, (ox, sc) in enumerate(((0, 1.0), (.34, .62), (-.32, .7))):
        prof = [(0, 0, .16), (.02, .20, .14), (.10, .38, .10), (.24, .46, .07), (.34, .40, .04), (.35, .31, .006)]
        m.tube([((ox, y * sc, z * sc), w * sc, .035 * sc + .01, 'x', FOAM if i > 2 else BLUE) for i, (z, y, w) in enumerate(prof)], BLUE, 'x', 7)
        for k in range(3): m.ball((ox + r.uniform(-.1, .1), (.36 + r.uniform(0, .16)) * sc, (.38 + r.uniform(0, .1)) * sc), .028, FOAM, 'x', 5, 3)


def grass(m, r):
    for i in range(7):
        a, l = r.uniform(0, 6.28), r.uniform(.22, .42); c, s = math.cos(a), math.sin(a); x, z = r.uniform(-.1, .1), r.uniform(-.1, .1)
        v = [m.vert(p, LEAF if i % 2 else MOSS, 'x') for p in ((x - s * .02, 0, z + c * .02), (x + s * .02, 0, z - c * .02), (x + c * l * .5, l, z + s * l * .5))]; m.f.append(tuple(v))


def rank(m, r):
    """Far background soldier."""
    m.tube([((0, 0, 0), .17, .13), ((0, .5, 0), .20, .15), ((0, .9, 0), .15, .12), ((0, 1.35, 0), .20, .13), ((0, 1.5, 0), .08, .08)], INK, 'x', 5)
    m.tube([((0, 1.58, 0), .28, .28), ((0, 1.76, 0), .01, .01)], srgb('6b6152'), 'x', 6); m.tube([((.24, .1, .1), .015, .015), ((.24, 2.4, .1), .012, .012)], INK, 'x', 3)


def mountain(m, r):
    """Ridge silhouette strip, 100 m wide, faded towards the base by the fog."""
    n = 60; hs = []; h = 14
    for i in range(n + 1):
        t = i / n; h = 16 + 13 * math.sin(t * 5.1 + r.random() * .25) + 7 * math.sin(t * 13 + 1) + r.uniform(-1.6, 1.6); hs.append(max(3, h) * min(1, 5 * t, 5 * (1 - t)))
    a = [m.vert((-50 + 100 * i / n, -2, 0), STONE, 'x') for i in range(n + 1)]; b = [m.vert((-50 + 100 * i / n, hs[i], 0), INK, 'x') for i in range(n + 1)]
    for i in range(n): m.f.append((a[i], a[i + 1], b[i + 1], b[i]))


KIT = dict(Torii=torii, Lantern=lantern, Banner=banner, RockA=rock, RockB=rock, Pine=pine, Lily=lily, Bamboo=bamboo, Wave=wave, Grass=grass, Rank=rank, MountainA=mountain, MountainB=mountain)
reset(); obs = []
for i, (n, fn) in enumerate(KIT.items()):
    m = Mesh(); fn(m, random.Random(i * 7 + 3)); ob = m.build(n); export(n, [ob]); ob.hide_render = True; obs.append(ob)
if '--preview' in sys.argv:
    out = sys.argv[sys.argv.index('--preview') + 1]
    x = 0
    for ob, s in zip(obs, (.35, .8, .4, .9, .9, .38, 2.4, .8, 3, 3.5, 1, .02, .02)):
        ob.hide_render = False; ob.scale = (s,) * 3; ob.location = B((x, 0, 0)); x += 2.6
    preview(out + '/props.png', [None], target=(x / 2 - 1, 1.2, 0), dist=34, yaw=0, pitch=8, size=1500, cols=1)
