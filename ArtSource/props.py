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
    m.solid = True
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
    for ox, z, sc, face in ((0, 0, 1.0, 1), (-.34, .16, .62, 1), (.36, -.14, .5, -1)):
        prof = [(-.44, .01, .02), (-.20, .08, .08), (.02, .22, .115), (.18, .36, .10), (.33, .41, .065), (.43, .34, .04), (.41, .24, .008)]
        m.tube([((ox + x * sc * face, y * sc, z), w * sc, .45 * w * sc + .008, 'x', FOAM if i > 3 else BLUE) for i, (x, y, w) in enumerate(prof)], BLUE, 'x', 8)
        for k in range(4): m.ball((ox + (.46 + r.uniform(-.1, .1)) * sc * face, (.30 + r.uniform(-.12, .2)) * sc, z + r.uniform(-.05, .05)), .026 * sc + .006, FOAM, 'x', 5, 3)


def grass(m, r):
    for i in range(7):
        a, l = r.uniform(0, 6.28), r.uniform(.22, .42); c, s = math.cos(a), math.sin(a); x, z = r.uniform(-.1, .1), r.uniform(-.1, .1)
        v = [m.vert(p, LEAF if i % 2 else MOSS, 'x') for p in ((x - s * .02, 0, z + c * .02), (x + s * .02, 0, z - c * .02), (x + c * l * .5, l, z + s * l * .5))]; m.f.append(tuple(v))


def maple(m, r):
    """Gnarled trunk and layered clouds of small pointed leaves."""
    M1, M2, M3 = srgb('b3272a'), srgb('cf3a2b'), srgb('8c1f2b'); B1 = srgb('3a2f33')
    def limb(pts, r0, r1, sides=7): n = len(pts) - 1; m.tube([(p, r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * i / n) for i, p in enumerate(pts)], B1, 'x', sides)
    limb([(0, -.1, 0), (.10, .7, .06), (-.12, 1.5, .02), (.16, 2.2, -.10)], .30, .19, 9); limb([(.16, 2.2, -.10), (.9, 3.0, -.35), (1.7, 3.5, -.30)], .17, .05); limb([(-.02, 1.75, 0), (-.9, 2.6, .35), (-1.8, 3.1, .5)], .15, .045); limb([(.16, 2.2, -.10), (.05, 3.2, .35), (.35, 4.2, .6)], .14, .04); limb([(.16, 2.2, -.1), (-.5, 3.3, -.7), (-.8, 3.9, -1.2)], .12, .035)
    for k in range(5): a = 1.26 * k + .3; limb([(math.cos(a) * .16, .28, math.sin(a) * .16), (math.cos(a) * .55, .05, math.sin(a) * .55), (math.cos(a) * .95, -.06, math.sin(a) * .95)], .13, .03, 5)
    def leaf(c, s, col):
        yaw, tip = r.uniform(0, 6.28), r.uniform(-.5, .5); u = Vector((math.cos(yaw), tip * .6, math.sin(yaw))).normalized(); w = u.cross(Vector((r.uniform(-.3, .3), 1, r.uniform(-.3, .3)))).normalized(); o = Vector(c)
        star = [(0, .16), (.62, .10), (.22, -.20)]; mid = m.vert(o, col, 'x'); ring = []
        for i in range(5):
            a = math.radians(-100 + 50 * i); d = u * math.cos(a) + w * math.sin(a); e = math.radians(-75 + 50 * i); g = u * math.cos(e) + w * math.sin(e); ring.append(m.vert(o + d * s * (1 if i == 2 else .8), col, 'x'))
            if i < 4: ring.append(m.vert(o + g * s * .36, col, 'x'))
        for a, b in zip(ring, ring[1:]): m.f.append((mid, a, b))
    for c, s in (((1.7, 3.65, -.3), 1.25), ((-1.85, 3.25, .5), 1.2), ((.35, 4.45, .6), 1.45), ((-.85, 4.1, -1.2), 1.15), ((.9, 3.4, .9), .9), ((0, 3.7, -.2), 1.3), ((-.9, 3.2, 1.2), .8)):
        for i in range(int(125 * s)):
            a, q = r.uniform(0, 6.28), math.sqrt(r.random()); h = r.uniform(-.5, .5); lobe = 1 + .22 * math.sin(a * 3 + c[0] * 5); leaf((c[0] + math.cos(a) * q * 1.15 * s * lobe, c[1] + (.30 - .55 * q * q + h * .42) * s, c[2] + math.sin(a) * q * 1.15 * s * lobe), r.uniform(.20, .34), (M1, M2, M2, M3)[i % 4])
        for k in range(4): a = 1.57 * k + c[2]; m.ball((c[0] + math.cos(a) * .34 * s, c[1] + r.uniform(-.12, .05), c[2] + math.sin(a) * .34 * s), (.38 * s, .17 * s, .38 * s), M3, 'x', 7, 3)


def greatcedar(m, r):
    """A trunk to stand beside: deep bark, wide roots, and the first ragged boughs high up."""
    D1, D2 = srgb('40343a'), srgb('564650'); n = 18; hs = [-.3, .25, .9, 2.2, 4.5, 8, 12, 17, 22]; rows = []
    for i, y in enumerate(hs):
        rad = (1.95, 1.62, 1.36, 1.20, 1.10, .98, .82, .58, .22)[i]; row = []
        for k in range(n): a = 2 * math.pi * k / n; q = rad * (1 + (.16 if k % 3 == 0 else -.07) * (1.6 if i < 3 else 1) * (1 + .3 * math.sin(k * 5.1 + y * .4))) + r.uniform(-.02, .02); row.append(m.vert((math.cos(a + y * .015) * q + .25 * math.sin(y * .16), y, math.sin(a + y * .015) * q), D2 if k % 3 == 0 else D1, 'x'))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for k in range(n): m.f.append((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    for k in range(7): a = .9 * k + r.uniform(-.2, .2); l = r.uniform(2.2, 3.1); m.tube([((math.cos(a) * 1.0, .75, math.sin(a) * 1.0), .34, .34), ((math.cos(a) * 1.8, .28, math.sin(a) * 1.8), .24, .24), ((math.cos(a + .15) * l, -.08, math.sin(a + .15) * l), .07, .07)], D1, 'x', 6)
    for i in range(16):
        y = 7.5 + i * .95; a = i * 2.4; l = (4.6 - .21 * i) * r.uniform(.85, 1.15); x0 = .25 * math.sin(y * .16); tip = (x0 + math.cos(a) * l, y - .9, math.sin(a) * l); m.tube([((x0 + math.cos(a) * .5, y, math.sin(a) * .5), .12, .12), (tip, .03, .03)], D1, 'x', 5)
        for j in range(3):
            u = .5 + .25 * j; c = (x0 + math.cos(a) * l * u, y - .9 * u + .1, math.sin(a) * l * u); R = l * .52 * (1.15 - .2 * j); top = m.vert((c[0], c[1] + .55, c[2]), PINE2 if i % 2 else PINE, 'x'); low = m.vert((c[0], c[1] + .05, c[2]), srgb('26342f'), 'x'); ro = []
            for k in range(14): b = math.pi * k / 7; q = R * (r.uniform(.9, 1.25) if k % 2 == 0 else .55); ro.append(m.vert((c[0] + math.cos(b) * q, c[1] - (.42 * r.uniform(.6, 1.3) if k % 2 == 0 else -.05), c[2] + math.sin(b) * q), srgb('26342f') if k % 2 == 0 else PINE, 'x'))
            for k in range(14): m.f.append((ro[k], ro[(k + 1) % 14], top)); m.f.append((ro[(k + 1) % 14], ro[k], low))


def susuki(m, r):
    """Autumn plume grass: arching blades and feathery silver heads."""
    G1, G2, P1, P2 = srgb('c9b56a'), srgb('a8a05c'), srgb('fff6dc'), srgb('f0dca6')
    G1, G2, P1, P2 = (q[:3] + (.30,) for q in (G1, G2, P1, P2)); wind = Vector((1, 0, 0))
    for i in range(12):
        a, l = r.uniform(0, 6.28), r.uniform(.5, .9); c, s = math.cos(a), math.sin(a); x, z = c * r.uniform(0, .14), s * r.uniform(0, .14); pts = [(x, 0, z), (x + c * l * .25, l * .75, z + s * l * .25), (x + c * l * .62, l * .92, z + s * l * .62), (x + c * l * .95, l * .74, z + s * l * .95)]; w = (.016, .02, .014, .002)
        ids = [(m.vert((p[0] - s * q, p[1], p[2] + c * q), G1 if i % 2 else G2, 'x'), m.vert((p[0] + s * q, p[1], p[2] - c * q), G1 if i % 2 else G2, 'x')) for p, q in zip(pts, w)]
        for (a0, a1), (b0, b1) in zip(ids, ids[1:]): m.f.append((a0, a1, b1, b0))
    for i in range(7):      # every head is one long feather that the wind has combed to the same side
        a, h = .9 * i + r.uniform(-.4, .4), r.uniform(1.15, 1.75); o = Vector((math.cos(a) * .06, 0, math.sin(a) * .06)); out = (Vector((math.cos(a), 0, math.sin(a))) * .30 + wind * .55); path = [o + out * h * .42 * u ** 2.2 + Vector((0, h * (u - .10 * u ** 5), 0)) for u in (0, .3, .55, .75, .9, 1)]; m.tube([(p, .006, .006) for p in path], G1, 'x', 3, cap=(False, False)); top, d = path[-1], (path[-1] - path[-2]).normalized(); L = r.uniform(.42, .60)
        for j in range(22):
            u = j / 21; p = top - d * L * .55 * (1 - u) + (wind * .75 + out * .4 + Vector((0, -.55, 0)) * u) * L * .55 * u; b = r.uniform(-1, 1); q = (wind * (.55 + .5 * u) + out * .35 + Vector((0, .30 - .85 * u, b * .55))).normalized() * L * (.30 + .34 * math.sin(math.pi * min(1, .18 + u * .8))); e = Vector((0, .010, .012 * (1 if j % 2 else -1))); col = P1 if j % 3 else P2; m.f.append(tuple(m.vert(x, col, 'x') for x in (p, p + q * .45 + e, p + q + Vector((0, -.05, 0)), p + q * .45 - e)))



def fern(m, r):
    """A ring of arching fronds."""
    G1, G2 = srgb('4c6a45', .35), srgb('74905a', .35)
    for i in range(9):
        a, L = i * .70 + r.uniform(-.25, .25), r.uniform(.55, .95); d = Vector((math.cos(a), 0, math.sin(a))); e = Vector((-d.z, 0, d.x)); path = [d * L * u + Vector((0, L * .62 * math.sin(u * 2.35), 0)) for u in (0, .2, .4, .6, .8, 1)]; col = G1 if i % 2 else G2
        for k in range(1, 11):
            u = k / 11; q = u * 5; n = int(q); p = path[n].lerp(path[min(5, n + 1)], q - n); w = .30 * L * math.sin(math.pi * (.10 + .84 * u)) + .02
            for s in (-1, 1): v = [m.vert(x, col, 'x') for x in (p - d * .035 * L, p + e * s * w + d * w * .45 - Vector((0, w * .22, 0)), p + d * .045 * L)]; m.f.append(tuple(v))
        m.tube([(p, .008, .008) for p in path], G1, 'x', 3, cap=(False, False))


def roots(m, r):
    """A knot of black ink that has grown over the ground. The game shrinks it when it is cut."""
    for i in range(17):
        a, b = r.uniform(0, 6.28), r.uniform(1.9, 4.4); R0, R1 = r.uniform(.8, 1.7), r.uniform(.8, 1.7); h, w0 = r.uniform(.25, 1.15), r.uniform(.07, .17); A, C = Vector((math.cos(a) * R0, -.12, math.sin(a) * R0)), Vector((math.cos(a + b) * R1, -.12, math.sin(a + b) * R1)); side = (C - A).cross(Vector((0, 1, 0))).normalized(); coil = r.uniform(2.0, 4.5); wob = r.uniform(.12, .34); path = []
        for k in range(13): u = k / 12; path.append((A.lerp(C, u) + side * wob * math.sin(u * coil * 3.1 + i) + Vector((0, h * math.sin(u * math.pi) ** .7 + wob * .5 * math.cos(u * coil * 3.1 + i) * math.sin(u * math.pi), 0)), w0 * (.35 + .65 * math.sin(math.pi * min(1, .12 + u * .80)))))
        m.tube([(p, q, q) for p, q in path], INK, 'x', 6)
        for k in (3, 6, 9): p, q = path[k]; d = Vector((r.uniform(-1, 1), r.uniform(.4, 1), r.uniform(-1, 1))).normalized(); m.tube([(p, q * .5, q * .5), (p + d * .24, .004, .004)], INK, 'x', 4)


def bridgebroken(m, r):
    """What is left of a bridge: two ends that reach over the water, along z, 10.8 m of river between the banks."""
    W, W2 = srgb('6b5140'), srgb('574236')
    for e in (-1, 1):
        for i in range(8):
            z = e * (8.2 - i * .62); cut = max(0, i - 4); off = r.uniform(-.25, .25) * cut; w = 4.6 - cut * r.uniform(.5, .95); m.box((off, .05 - .035 * cut, z), (w, .14, .56), W if i % 2 else W2, 'x', (e * cut * 3.0, r.uniform(-3, 3) * (1 + cut), 0))
        for x in (-1, 1):
            m.box((x * 2.0, -.04, e * 6.5), (.24, .20, 3.8), DARK, 'x')
            for i, z in enumerate((8.0, 6.3, 4.7)): h = (1.25, 1.12, .62)[i] * (1 if x * e > 0 or i < 2 else .7); m.tube([((x * 2.25, -.8, e * z), .13, .13), ((x * 2.25 + .04 * i, h, e * z), .11, .11)], VERM, 'x', 7); m.tube([((x * 2.25 + .04 * i, h, e * z), .15, .15), ((x * 2.25 + .04 * i, h + .12, e * z), .13, .13)], DARK, 'x', 7)
            m.tube([((x * 2.25, 1.02, e * 8.1), .07, .07), ((x * 2.27, .95, e * 6.3), .07, .07), ((x * 2.34, .74, e * 5.2), .055, .055)], VERM, 'x', 6)
    for z, x, y in ((2.1, .7, -.12), (-1.6, -.9, -.12)): m.box((x, y, z), (1.9, .10, .30), W2, 'x', (0, 34 * (1 if z > 0 else -1), 4))
    for x, z in ((1.9, 2.2), (-1.9, -1.9)): m.tube([((x, -1, z), .15, .15), ((x + .1, .45, z), .13, .13), ((x + .1, .72, z + .05), .02, .02)], VERM, 'x', 7)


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


def bridge(m, r):
    """Flat deck, top at y = 0.12. The railings carry the arch."""
    W, W2 = srgb('7a5a40'), srgb('684a36'); n = 20
    for i in range(n): m.box((r.uniform(-.05, .05), .03, -7.6 + 15.2 * i / (n - 1)), (8.7, .18, .72), W if i % 2 else W2, 'x')
    for x in (-1, 1):
        rise = lambda z: .42 * math.cos(z / 8 * math.pi / 2); m.box((x * 4.32, .10, 0), (.34, .34, 16), DARK, 'x')
        zs = [-7.7 + 15.4 * i / 6 for i in range(7)]
        for i, z in enumerate(zs):
            h = 1.30 + rise(z) + (.22 if i in (0, 6) else 0); m.tube([((x * 4.32, 0, z), .17, .17), ((x * 4.32, h, z), .15, .15)], VERM, 'x', 7); m.tube([((x * 4.32, h - .04, z), .20, .20), ((x * 4.32, h + .20, z), .19, .19)], DARK, 'x', 7)
            m.tube([((x * 4.32, h + .18, z), .07, .07), ((x * 4.32, h + .30, z), .15, .15), ((x * 4.32, h + .42, z), .10, .10), ((x * 4.32, h + .60, z), .008, .008)], GOLD, 'x', 7)
        run = [-8.0 + 16 * i / 12 for i in range(13)]
        m.tube([((x * 4.32, 1.16 + rise(z), z), .13, .10) for z in run], VERM, 'x', 6); m.tube([((x * 4.32, .66 + rise(z) * .7, z), .07, .07) for z in run], VERM, 'x', 5)
        for i in range(12): z = -7.05 + 14.1 * i / 11; m.tube([((x * 4.32, .15, z), .045, .045), ((x * 4.32, 1.12 + rise(z), z), .045, .045)], DARK, 'x', 4, cap=(False, False))


def roof(m, y, w, d, h, top, curl, col, col2, n=5):
    """Curved hip roof: eaves w by d at height y, corners lifted by curl, closing to a ridge of length top."""
    def ring(t):
        k = 1 - t; hw, hd, yy = top / 2 + (w - top) / 2 * k, d / 2 * k + .06, y + h * (1 - (1 - t) ** .62) if t < 1 else y + h; out = []
        for (ax, az), (bx, bz) in (((-1, 1), (1, 1)), ((1, 1), (1, -1)), ((1, -1), (-1, -1)), ((-1, -1), (-1, 1))):
            for i in range(n):
                u = i / n; e = abs(2 * u - 1) ** 2.4; out.append(((ax + (bx - ax) * u) * hw, yy + curl * e * k ** 2, (az + (bz - az) * u) * hd))
        return out
    lv = [[m.vert(p, col if i else col2, 'x') for p in ring(t)] for i, t in enumerate((0, .22, .48, .76, 1))]; lo = [m.vert((p[0] * .97, p[1] - .16, p[2] * .97), col2, 'x') for p in ring(0)]; c = 4 * n
    for a, b in zip([lo] + lv, lv):
        for k in range(c): m.f.append((a[k], a[(k + 1) % c], b[(k + 1) % c], b[k]))
    m.f.append(tuple(lo)); m.f.append(tuple(lv[-1]))


def well(m, r):
    """Colour well: rim top 0.86, bowl floor 0.5, so the pigment can lie at 0.8 inside radius 1.3."""
    for row in range(2):
        for k in range(12):
            a = 2 * math.pi * (k + row * .5) / 12; s = r.uniform(.94, 1.04); m.box((math.sin(a) * 1.52, .20 + .40 * row, math.cos(a) * 1.52), (.86 * s, .42, .42 * s), (STONE, STONE2, STONE)[(k + row) % 3], 'x', (0, math.degrees(a), 0), taper=.95)
    n = 16; ring = lambda rad, y, c: [m.vert((math.sin(2 * math.pi * k / n) * rad, y, math.cos(2 * math.pi * k / n) * rad), c, 'x') for k in range(n)]
    L = [ring(1.70, .74, STONE), ring(1.72, .86, STONE), ring(1.34, .86, STONE), ring(1.30, .60, DARK), ring(.95, .50, DARK)]
    for a, b in zip(L, L[1:]):
        for k in range(n): m.f.append((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    m.f.append(tuple(L[-1]))
    for k in range(6): a = 1.05 * k + .3; m.ball((math.sin(a) * 1.72, .10, math.cos(a) * 1.72), (.34, .20, .30), MOSS if k % 2 else STONE2, 'x', 7, 3)
    for x in (-1, 1): m.box((x * 1.52, .45, 0), (.36, .9, .36), DARK, 'x'); m.tube([((x * 1.52, .5, 0), .12, .12), ((x * 1.44, 2.62, 0), .10, .10)], VERM, 'x', 8)
    m.tube([((-1.85, 2.42, 0), .09, .09), ((1.85, 2.42, 0), .09, .09)], VERM, 'x', 7); m.tube([((-1.15, 2.05, 0), .045, .045), ((0, 1.92, 0), .075, .075), ((1.15, 2.05, 0), .045, .045)], srgb('d8c49a'), 'x', 6)
    for k in range(4): x = -.75 + .5 * k; m.sheet([[(x - .07, 1.94, .02), (x + .07, 1.94, .02)], [(x - .02, 1.76, .05), (x + .12, 1.76, .05)], [(x - .08, 1.58, .02), (x + .06, 1.58, .02)]], PAPER, 'x', .012)
    roof(m, 2.60, 4.0, 2.2, .62, 2.3, .30, DARK, srgb('3f3a47'), 4); m.tube([((-1.40, 3.34, 0), .05, .05), ((-1.10, 3.24, 0), .09, .09), ((1.10, 3.24, 0), .09, .09), ((1.40, 3.34, 0), .05, .05)], DARK, 'x', 6)
    for x in (-1, 1): m.ball((x * 1.42, 3.36, 0), (.07, .09, .07), GOLD, 'x', 6, 3)


def house(m, r):
    """Small temple hall for the background, front on +z."""
    m.box((0, .30, 0), (8.4, .60, 6.4), STONE, 'x'); m.box((0, .66, 0), (8.0, .14, 6.0), DARK, 'x')
    for i in range(3): m.box((0, .12 + .18 * i, 3.75 - .28 * i), (2.6, .22, .34), STONE2, 'x')
    m.box((0, 2.0, 0), (6.4, 2.7, 4.4), PAPER, 'x')
    for z in (-1, 1):
        for i in range(5): m.tube([((-3.5 + 1.75 * i, .7, z * 2.55), .17, .17), ((-3.5 + 1.75 * i, 3.45, z * 2.55), .15, .15)], VERM, 'x', 8)
        for y in (1.15, 2.95): m.box((0, y, z * 2.28), (6.5, .14, .14), DARK, 'x')
        for i in range(9): m.box((-2.8 + .7 * i, 2.05, z * 2.24), (.07, 1.8, .10), DARK, 'x')
        m.box((0, 3.35, z * 2.55), (7.5, .24, .26), VERM, 'x'); m.tube([((-4.0, 1.25, z * 2.95), .06, .06), ((4.0, 1.25, z * 2.95), .06, .06)], VERM, 'x', 5)
    for x in (-1, 1):
        for y in (1.15, 2.95): m.box((x * 3.24, y, 0), (.14, .14, 4.5), DARK, 'x')
        m.box((x * 3.5, 3.35, 0), (.26, .24, 5.3), VERM, 'x')
    for i in range(7): m.box((-3.3 + 1.1 * i, 3.58, 0), (.22, .22, 5.9), DARK, 'x')
    TILE, TILE2 = srgb('2f2b38'), srgb('4a4553'); roof(m, 3.62, 9.4, 7.4, 1.55, 5.6, .75, TILE, TILE2, 6); m.box((0, 5.25, 0), (4.4, .75, 1.9), PAPER, 'x'); roof(m, 5.45, 6.6, 3.7, 1.15, 3.6, .55, TILE, TILE2, 5)
    m.tube([((-2.15, 6.92, 0), .09, .09), ((-1.75, 6.66, 0), .17, .20), ((1.75, 6.66, 0), .17, .20), ((2.15, 6.92, 0), .09, .09)], TILE2, 'x', 7)
    for x in (-1, 1):
        m.tube([((x * 2.12, 6.86, 0), .11, .11), ((x * 2.02, 7.15, 0), .05, .05), ((x * 2.20, 7.36, 0), .006, .006)], GOLD, 'x', 6); m.tube([((x * 1.75, 3.1, 2.95), .02, .02), ((x * 1.75, 2.95, 2.95), .15, .15), ((x * 1.75, 2.55, 2.95), .15, .15), ((x * 1.75, 2.45, 2.95), .08, .08)], srgb('ffd27a', .4), 'x', 7)


def cedar(m, r):
    """Tall and narrow: ragged ink skirts stacked on a leaning trunk."""
    bend = lambda y: .22 * math.sin(y * .55); m.tube([((bend(y), y, 0), .30 - .028 * y, .30 - .028 * y) for y in (0, 1.2, 3, 5, 7, 8.6)], BARK, 'x', 7)
    for k in range(4): a = 1.6 * k; m.tube([((math.cos(a) * .12, .45, math.sin(a) * .12), .13, .13), ((math.cos(a) * .55, 0, math.sin(a) * .55), .03, .03)], BARK, 'x', 5)
    for i in range(10):
        y = 1.55 + i * .74; R = (1.62 - .135 * i) * r.uniform(.88, 1.12); n = 9; x0, ox, oz = bend(y), r.uniform(-.12, .12), r.uniform(-.12, .12); top = m.vert((x0, y + .92 - .02 * i, 0), PINE2 if i % 2 else PINE, 'x'); low = m.vert((x0, y + .18, 0), srgb('26342f'), 'x'); ro = []
        for k in range(2 * n):
            a = math.pi * k / n + i * .4; q = R * (r.uniform(.92, 1.18) if k % 2 == 0 else .60); ro.append(m.vert((x0 + ox + math.cos(a) * q, y - (.34 * r.uniform(.7, 1.3) if k % 2 == 0 else -.08), oz + math.sin(a) * q), srgb('26342f') if k % 2 == 0 else PINE, 'x'))
        for k in range(2 * n): m.f.append((ro[k], ro[(k + 1) % (2 * n)], top)); m.f.append((ro[(k + 1) % (2 * n)], ro[k], low))


def reeds(m, r):
    for i in range(20):
        a, l, o = r.uniform(0, 6.28), r.uniform(.8, 1.6), r.uniform(0, .38); c, s = math.cos(a), math.sin(a); x, z = c * o, s * o; b = r.uniform(.12, .42) * l
        m.tube([((x, 0, z), .022, .010), ((x + c * b * .22, l * .5, z + s * b * .22), .026, .010), ((x + c * b, l * r.uniform(.86, 1), z + s * b), .002, .002)], (LEAF, MOSS, PINE2)[i % 3], 'x', 3, cap=(False, False))
    for i in range(5):
        a, l = 1.26 * i + .4, r.uniform(1.15, 1.6); x, z = math.cos(a) * .2, math.sin(a) * .2; m.tube([((x, 0, z), .012, .012), ((x * 1.5, l, z * 1.5), .009, .009)], STEM, 'x', 4, cap=(False, False)); m.tube([((x * 1.38, l * .78, z * 1.38), .02, .02), ((x * 1.40, l * .81, z * 1.40), .045, .045), ((x * 1.49, l * .97, z * 1.49), .042, .042), ((x * 1.52, l * 1.02, z * 1.52), .006, .006)], srgb('5a3a2c'), 'x', 6)


def boat(m, r):
    """River boat, bow on +z, waterline near y = 0.15."""
    W, W2 = srgb('5e4636'), srgb('7a5a40'); st = [(-2.5, .30, .78, .42), (-1.9, .56, .60, .12), (-1.0, .72, .52, .02), (0, .78, .50, 0), (1.0, .70, .54, .02), (1.8, .46, .68, .14), (2.35, .18, .92, .42), (2.6, .04, 1.12, .78)]
    def skin(off, col): return [[m.vert((x * max(w - off, .012), lo + off + (hi - lo - off) * y, z), col, 'x') for x, y in ((-1, 1), (-.94, .5), (-.70, .12), (0, 0), (.70, .12), (.94, .5), (1, 1))] for z, w, hi, lo in st]
    A, Q = skin(0, W), skin(.07, W2)
    for a, b in zip(A, A[1:]):
        for k in range(6): m.f.append((a[k], a[k + 1], b[k + 1], b[k]))
    for a, b in zip(Q, Q[1:]):
        for k in range(6): m.f.append((b[k], b[k + 1], a[k + 1], a[k]))
    for i in range(len(A) - 1):
        for k in (0, 6): m.f.append((A[i][k], A[i + 1][k], Q[i + 1][k], Q[i][k]))
    for e in (0, -1):
        for k in range(6): m.f.append((A[e][k], A[e][k + 1], Q[e][k + 1], Q[e][k]))
    for x in (-1, 1): m.tube([((x * w, hi + .02, z), .05, .04) for z, w, hi, lo in st], DARK, 'x', 5)
    for z, w in ((-1.35, .60), (0, .74), (1.25, .58)): m.box((0, .40, z), (w * 2, .06, .30), W2, 'x')
    m.tube([((.30, .50, -1.9), .025, .025), ((1.05, .78, .35), .025, .025), ((1.30, .88, 1.0), .11, .02), ((1.45, .93, 1.4), .09, .015)], BARK, 'x', 5); m.tube([((0, .85, 2.42), .03, .03), ((0, 1.95, 2.30), .025, .025), ((0, 2.02, 2.62), .02, .02)], DARK, 'x', 5)
    m.tube([((0, 1.92, 2.62), .07, .07), ((0, 1.86, 2.62), .15, .15), ((0, 1.56, 2.62), .15, .15), ((0, 1.50, 2.62), .07, .07)], srgb('ffd27a', .4), 'x', 7)



# QuestView.cs puts the blossoms at the same tips
TIPS = [(-2.2, 3.5, .4), (2.3, 3.7, .7), (-.6, 4.6, -1.4), (.9, 5.0, -.1), (-1.2, 4.8, .9), (1.7, 4.4, -1.2), (-2.6, 4.0, -.9), (.2, 4.2, 1.8), (2.9, 3.1, -.3), (-.1, 5.5, .3)]


def cherry(m, r):
    """An old cherry tree in winter: a twisted trunk and bare branches."""
    trunk = [(0, 0, 0), (.22, .7, .05), (-.05, 1.5, .12), (.12, 2.3, 0), (0, 3.0, .05)]; m.tube([(p, .46 - i * .06, .42 - i * .055) for i, p in enumerate(trunk)], BARK, 'x', 9)
    for k in range(6): a = 1.05 * k + .3; m.tube([((math.cos(a) * .25, .35, math.sin(a) * .25), .17, .13), ((math.cos(a) * .95, .02, math.sin(a) * .95), .05, .03)], BARK, 'x', 5)
    for x, y, z in TIPS:
        y0 = r.uniform(1.9, 2.9); bend = (x * .45 + r.uniform(-.2, .2), y0 + (y - y0) * .35 + .25, z * .45 + r.uniform(-.2, .2)); m.tube([((x * .05, y0, z * .05), .17, .16), (bend, .11, .10), ((x, y, z), .035, .035)], BARK, 'x', 6)
        for q in range(3): a = r.uniform(0, 6.28); m.tube([((x * .8, y0 + (y - y0) * .8, z * .8), .035, .035), ((x * .8 + math.cos(a) * .7, y + r.uniform(0, .4), z * .8 + math.sin(a) * .7), .010, .010)], BARK, 'x', 4)


def blossom(m, r):
    """One cloud of blossom, about two metres wide. White, so that the game can tint it."""
    for i in range(7):
        a = .9 * i; d = 0 if i == 0 else r.uniform(.45, .72); n = len(m.v); m.ball((math.cos(a) * d, r.uniform(-.10, .26) + (.18 if i == 0 else 0), math.sin(a) * d), (.52 if i else .70, .34 if i else .46, .52 if i else .70), srgb('ffffff') if i % 2 == 0 else srgb('e6dcdc'), 'x', 9, 5)
        for j in range(n, len(m.v)): m.v[j] *= r.uniform(.93, 1.09)


def warpole(m, r):
    m.tube([((0, 0, 0), .16, .16), ((0, 9.6, 0), .10, .10)], DARK, 'x', 8); m.tube([((-.35, 9.1, 0), .08, .08), ((3.1, 9.1, 0), .07, .07)], VERM, 'x', 6); m.ball((0, 9.8, 0), (.22, .30, .22), GOLD, 'x', 8, 5)
    for k in range(4): a = math.pi / 2 * k + .5; m.tube([((0, 2.1, 0), .03, .03), ((math.cos(a) * 1.5, 0, math.sin(a) * 1.5), .03, .03)], BARK, 'x', 4)


def warflag(m, r):
    m.sheet([[(.18 + 2.7 * k / 4, 8.95 - i * .62 - .05 * k, .16 * math.sin(i * .8 + k * .9)) for k in range(5)] for i in range(11)], srgb('ffffff'), 'x', .03)


def warcrest(m, r):
    """A ring with a stroke through it, on both sides of the cloth."""
    for side in (-.24, .24):
        ring = [(1.5 + math.cos(a) * .82, 6.7 + math.sin(a) * .82, side) for a in [2 * math.pi * k / 20 for k in range(19)]]; m.tube([(p, .13 if 3 < i < 15 else .08, .05) for i, p in enumerate(ring)], srgb('ffffff'), 'x', 5); m.tube([((.95, 6.15, side), .05, .04), ((1.5, 6.75, side), .16, .05), ((2.1, 7.2, side), .04, .04)], srgb('ffffff'), 'x', 5)


def gate(m, r):
    """The castle gate the General guards, the landmark of the first map: two storeys, 13 m high, front on -z, open doors."""
    for x in (-1, 1):
        for k in range(5):
            y = .55 + 1.1 * k; m.box((x * (8.4 - .16 * k), y, 0), (7.6 - .32 * k, 1.08, 5.6 - .30 * k), STONE if k % 2 else STONE2, 'x')
        for k in range(9): m.box((x * r.uniform(5.2, 11), r.uniform(.4, 4.6), -2.78 + .02 * k), (r.uniform(.9, 1.7), r.uniform(.5, .8), .16), (STONE, STONE2, srgb('686370'))[k % 3], 'x')
        m.tube([((x * 4.3, 0, -1.6), .52, .52), ((x * 4.3, 6.3, -1.6), .46, .46)], VERM, 'x', 9); m.tube([((x * 4.3, 0, 1.6), .46, .46), ((x * 4.3, 6.3, 1.6), .42, .42)], VERM, 'x', 9)
        m.box((x * 3.5, 2.7, -3.0), (.24, 5.2, 3.0), srgb('5a2f28'), 'x', (0, x * 14, 0))
        for k in range(3): m.box((x * 3.48, 1.2 + 1.5 * k, -3.0), (.34, .16, 3.1), GOLD, 'x', (0, x * 14, 0))
        m.tube([((x * 6.3, 5.0, -3.0), .03, .03), ((x * 6.3, 4.6, -3.0), .30, .30), ((x * 6.3, 3.6, -3.0), .30, .30), ((x * 6.3, 3.4, -3.0), .16, .16)], srgb('ffb050', .5), 'x', 8)
    m.box((0, 6.0, 0), (15.0, .66, 4.6), DARK, 'x'); m.box((0, 6.0, -2.36), (9.6, .9, .3), VERM, 'x'); m.box((0, 7.5, 0), (13.6, 2.4, 4.0), PAPER, 'x')
    for k in range(8): m.box((-6.3 + 1.8 * k, 7.5, -2.06), (.26, 2.5, .2), VERM, 'x'); m.box((-6.3 + 1.8 * k, 7.5, 2.06), (.26, 2.5, .2), VERM, 'x')
    for k in range(7): m.box((-5.4 + 1.8 * k, 7.5, -2.06), (.9, 1.2, .12), DARK, 'x')
    T, T2 = srgb('2f2b38'), srgb('4a4553'); roof(m, 8.7, 18.4, 8.6, 1.9, 11.4, 1.3, T, T2, 6); m.box((0, 10.5, 0), (8.6, 1.3, 2.8), PAPER, 'x')
    for k in range(6): m.box((-3.75 + 1.5 * k, 10.5, -1.46), (.2, 1.3, .16), VERM, 'x')
    roof(m, 11.1, 13.0, 6.0, 1.8, 7.4, 1.1, T, T2, 6); m.tube([((-4.3, 13.3, 0), .14, .14), ((-3.6, 12.9, 0), .24, .28), ((3.6, 12.9, 0), .24, .28), ((4.3, 13.3, 0), .14, .14)], T2, 'x', 7)
    for x in (-1, 1): m.tube([((x * 4.2, 13.2, 0), .20, .20), ((x * 4.0, 13.8, 0), .12, .12), ((x * 4.4, 14.4, 0), .01, .01)], GOLD, 'x', 6)


def tent(m, r):
    """A soldier's tent of dark cloth, entrance on +z."""
    C, C2 = srgb('8d8375'), srgb('5b5363'); w, h, d = 1.9, 2.5, 2.3
    for z0, z1, c in ((-d, -d * .33, C), (-d * .33, d * .33, C2), (d * .33, d, C)):
        for x in (-1, 1): m.sheet([[(x * w * (1 - t) * (1 + .10 * math.sin(t * 3)), h * t - .16 * math.sin(t * math.pi), z0 + (z1 - z0) * k / 2) for k in range(3)] for t in (0, .25, .5, .75, 1)], c, 'x', .03)
    m.sheet([[(x * w * (1 - t), h * t, -d) for x in (-1, 0, 1)] for t in (0, .5, 1)], C2, 'x', .03)
    for z in (-1, 1): m.tube([((0, 0, z * (d + .05)), .06, .06), ((0, h + .35, z * (d + .05)), .05, .05)], BARK, 'x', 6)
    m.tube([((0, h + .04, -d - .3), .05, .05), ((0, h + .04, d + .3), .05, .05)], BARK, 'x', 6); m.box((.95, .30, d + .9), (.7, .6, .6), BARK, 'x', (0, 20, 0))
    for k in range(3): m.tube([((-1.5 + .16 * k, 0, d + .8), .03, .03), ((-1.2 + .10 * k, 2.4, d + .5), .02, .02)], DARK, 'x', 4); m.tube([((-1.2 + .10 * k, 2.35, d + .5), .06, .03), ((-1.16 + .10 * k, 2.75, d + .46), .004, .004)], STONE, 'x', 4)


def jar(m, r):
    """A tall jar of ink with a paper seal, to be broken."""
    G, G2 = srgb('4b5a78'), srgb('33405c'); prof = [(0, .34), (.10, .46), (.45, .66), (.85, .70), (1.15, .56), (1.32, .34), (1.42, .33), (1.52, .42)]
    m.tube([((0, y, 0), a, a) for y, a in prof], G, 'x', 14); m.tube([((0, .60, 0), .705, .705), ((0, .78, 0), .722, .722)], PAPER, 'x', 14, cap=(False, False)); m.ball((0, 1.54, 0), (.38, .16, .38), PAPER, 'x', 10, 4); m.tube([((0, 1.40, 0), .37, .37), ((0, 1.47, 0), .37, .37)], VERM, 'x', 10)
    for k in range(3): a = 2.1 * k; m.sheet([[(math.sin(a + u) * (.70 + .03), .98 - .30 * t, math.cos(a + u) * (.70 + .03)) for u in (-.13, .13)] for t in (0, .5, 1)], VERM, 'x', .01)
    m.ball((.72, .14, .40), (.30, .14, .24), INK, 'x', 8, 3); m.ball((-.50, .05, .66), (.34, .05, .26), INK, 'x', 8, 3)


def shrine(m, r):
    """A wayside shrine for a rest: a stone foot, a little house with a glowing window, a red apron of rope."""
    m.box((0, .22, 0), (1.9, .44, 1.7), STONE, 'x'); m.box((0, .62, 0), (1.3, .40, 1.2), STONE2, 'x'); m.box((0, 1.40, 0), (1.12, 1.16, .96), srgb('6d4a37'), 'x'); m.box((0, 1.40, .50), (.62, .78, .06), srgb('ffd27a', .55), 'x')
    for x in (-1, 1): m.box((x * .54, 1.40, .50), (.12, 1.2, .12), VERM, 'x'); m.box((x * .10, 1.40, .55), (.04, .80, .04), DARK, 'x')
    roof(m, 1.98, 2.3, 2.0, .62, 1.1, .26, DARK, srgb('3f3a47'), 4); m.tube([((-.66, 1.88, .66), .05, .05), ((0, 1.74, .72), .09, .09), ((.66, 1.88, .66), .05, .05)], srgb('d8c49a'), 'x', 6)
    for k in range(4): x = -.42 + .28 * k; m.sheet([[(x - .05, 1.76, .72), (x + .05, 1.76, .72)], [(x - .01, 1.62, .75), (x + .09, 1.62, .75)], [(x - .06, 1.48, .72), (x + .04, 1.48, .72)]], PAPER, 'x', .01)
    for x in (-1, 1): m.tube([((x * .72, .44, .66), .08, .08), ((x * .72, .66, .66), .10, .10), ((x * .72, .70, .66), .02, .02)], PAPER, 'x', 7); m.ball((x * .85, .10, -.62), (.28, .16, .24), MOSS, 'x', 7, 3)


def scroll(m, r):
    """A scroll on a stand, half unrolled."""
    for x in (-1, 1): m.tube([((x * .62, 0, .18), .05, .05), ((x * .62, 1.15, 0), .05, .05)], VERM, 'x', 6); m.tube([((x * .62, 0, -.30), .05, .05), ((x * .62, 1.12, -.02), .05, .05)], VERM, 'x', 6)
    m.box((0, 1.10, 0), (1.44, .10, .12), DARK, 'x'); m.tube([((-.82, 1.26, 0), .06, .06), ((-.66, 1.26, 0), .06, .06), ((-.65, 1.26, 0), .15, .15), ((.65, 1.26, 0), .15, .15), ((.66, 1.26, 0), .06, .06), ((.82, 1.26, 0), .06, .06)], PAPER, 'x', 10)
    m.sheet([[(x, 1.18 - .30 * t, .16 + .05 * math.sin(t * 5)) for x in (-.54, -.18, .18, .54)] for t in (0, .5, 1, 1.5, 2.0, 2.5)], PAPER, 'x', .015); m.tube([((-.60, .42, .20), .07, .07), ((.60, .42, .20), .07, .07)], GOLD, 'x', 7)
    ring = [(math.cos(a) * .20, .82 + math.sin(a) * .20, .24) for a in [2 * math.pi * k / 14 for k in range(12)]]; m.tube([(p, .035 if 2 < i < 9 else .018, .012) for i, p in enumerate(ring)], INK, 'x', 5)


def brazier(m, r):
    """An iron basket of embers on three legs, the foot of a column of smoke."""
    for k in range(3): a = 2.094 * k; m.tube([((math.sin(a) * .62, 0, math.cos(a) * .62), .06, .06), ((math.sin(a) * .34, 1.05, math.cos(a) * .34), .05, .05)], DARK, 'x', 5)
    m.tube([((0, .95, 0), .20, .20), ((0, 1.05, 0), .46, .46), ((0, 1.40, 0), .60, .60)], DARK, 'x', 10); m.ball((0, 1.38, 0), (.52, .16, .52), srgb('ff7a30', .7), 'x', 9, 4)
    for k in range(5): a = 1.26 * k; m.box((math.sin(a) * .24, 1.50, math.cos(a) * .24), (.12, .10, .52), BARK, 'x', (20, math.degrees(a), 0))


KIT = dict(Torii=torii, Lantern=lantern, Banner=banner, RockA=rock, RockB=rock, Pine=pine, Lily=lily, Bamboo=bamboo, Wave=wave, Grass=grass, Rank=rank, MountainA=mountain, MountainB=mountain, Bridge=bridge, Well=well, House=house, Cedar=cedar, Reeds=reeds, Boat=boat,
           Cherry=cherry, Blossom=blossom, WarPole=warpole, WarFlag=warflag, WarCrest=warcrest,
           Gate=gate, Tent=tent, Jar=jar, Shrine=shrine, Scroll=scroll, Brazier=brazier, Maple=maple, GreatCedar=greatcedar, Susuki=susuki, Roots=roots, BridgeBroken=bridgebroken, Fern=fern)
reset(); obs = []; only = sys.argv[sys.argv.index('--only') + 1].split(',') if '--only' in sys.argv else None      # rebuild some of them, for example --only Maple,Roots
for i, (n, fn) in enumerate(KIT.items()):
    if only and n not in only: continue
    m = Mesh(); fn(m, random.Random(i * 7 + 3)); ob = m.build(n); export(n, [ob]); ob.hide_render = True; obs.append(ob)
    if i > 12: print('EXPORTED size', n, 'tris', sum(len(p.vertices) - 2 for p in ob.data.polygons), 'dimensions', [round(x, 2) for x in ob.dimensions])
if '--new' in sys.argv:
    out = sys.argv[sys.argv.index('--new') + 1]; import subprocess; fs = []
    for ob, y, d in zip(obs[-11:-5], (6.5, 1.3, .8, 1.3, .8, .9), (40, 9.5, 4.6, 6.8, 4.2, 4.6)):
        ob.hide_render = False
        for yaw, pitch in ((0, 8), (215, 14)): f = f'{out}/_n{len(fs)}.png'; preview(f, [None], (0, y, 0), d, yaw, pitch, 420, 1); fs.append(f)
        ob.hide_render = True
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f'{out}/_n%d.png', '-vf', 'tile=4x3', '-frames:v', '1', out + '/props_finds.png']); [os.remove(f) for f in fs]
if '--pro' in sys.argv:      # the scenery of the prologue
    out = sys.argv[sys.argv.index('--pro') + 1]; import subprocess; fs = []
    for ob, y, d in zip(obs[-6:], (2.3, 7, .9, .7, 0, .4), (15, 46, 5.4, 6.5, 24, 3.4)):
        ob.hide_render = False
        for yaw, pitch in ((0, 6), (215, 16)): f = f'{out}/_n{len(fs)}.png'; preview(f, [None], (0, y, 0), d, yaw, pitch, 420, 1); fs.append(f)
        ob.hide_render = True
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f'{out}/_n%d.png', '-vf', 'tile=6x2', '-frames:v', '1', out + '/props_pro.png']); [os.remove(f) for f in fs]; sys.exit()
if '--preview' in sys.argv:
    out = sys.argv[sys.argv.index('--preview') + 1]
    x = 0
    for ob, s in zip(obs, (.35, .8, .4, .9, .9, .38, 2.4, .8, 3, 3.5, 1, .02, .02, .12, .6, .25, .22, 1.4, .4)):
        ob.hide_render = False; ob.scale = (s,) * 3; ob.location = B((x, 0, 0)); x += 2.6
    preview(out + '/props.png', [None], target=(x / 2 - 1, 1.2, 0), dist=34, yaw=0, pitch=8, size=1500, cols=1)
    import subprocess; fs = []
    for ob in obs[:13]: ob.hide_render = True
    for ob, y, d in zip(obs[13:], (1, 1.7, 3.6, 4.5, .8, .8, 3, 0, 5, 5, 6.7), (26, 9, 24, 22, 4.6, 9.5, 20, 6, 28, 28, 9)):
        ob.hide_render = False; ob.scale = (1,) * 3; ob.location = (0, 0, 0)
        for yaw, pitch in ((180, 5), (225, 16)): f = f'{out}/_p{len(fs)}.png'; preview(f, [None], (0, y, 0), d, yaw, pitch, 420, 1); fs.append(f)
        ob.hide_render = True
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', f'{out}/_p%d.png', '-vf', 'tile=6x4', '-frames:v', '1', out + '/props_new.png']); [os.remove(f) for f in fs]
