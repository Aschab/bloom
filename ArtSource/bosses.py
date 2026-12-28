"""Guardians as rigid parts, one FBX per part, real size. The game moves the parts in code.
Pivots and sockets are printed at the end so that code and models agree."""
import sys, os, math, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
INK, INK2, INK3, WATER, WATER2, FOAM, JADE, JADE2, BELLY, BELLY2, BONE, GOLD, EYE, RED, FUR, FUR2, FUR3 = map(srgb, (
    '1d1922', '34303c', '56515e', '2f6fd0', '39bebf', 'f4fbff', '4f9a78', '9fd6b4', 'eadcc0', 'c9b697', 'f2e8d2', 'c79a45', 'ffd27a', 'e0321f', 'fffaf0', 'e9e2da', '8a838c'))


# ---------------------------------------------------------------- shapes
def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))
def V(*p): return Vector(p)


def loft(m, rings, col, sides=12, square=1.0, cap=True):
    """Body along z. rings: (z, y, half width, height above y, depth below y). col(up -1..1, ring index) -> colour."""
    loops = []
    for i, (z, y, rx, up, dn) in enumerate(rings):
        loop = []
        for k in range(sides):
            a = 2 * math.pi * (k + .5) / sides; c, s = math.cos(a), math.sin(a)
            c, s = math.copysign(abs(c) ** square, c), math.copysign(abs(s) ** square, s)
            loop.append(m.vert((c * rx, y + s * (up if s > 0 else dn), z), col(s, i), 'x'))
        loops.append(loop)
    for a, b in zip(loops, loops[1:]):
        for k in range(sides): m.f.append((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
    if cap: m.f.append(tuple(loops[0])); m.f.append(tuple(loops[-1]))


def tuft(m, at, d, length, width, thick, c0, c1, curl=(0, 0, 0), n=(0, 1, 0), mid=.8, root=1.0):
    """One brush stroke: a flat blade that swells, bends by curl and ends in a point. n is the way its flat side looks."""
    at, d, curl, n = V(*at), V(*d).normalized(), V(*curl), V(*n)
    s = d.cross(n); s = (s if s.length > .05 else d.cross(V(.3, 1, .2))).normalized(); n = s.cross(d).normalized()
    a = [m.vert(at + p * root, c0, 'x') for p in (s * width / 2, n * thick / 2, -s * width / 2, -n * thick / 2)]
    c = at + d * length * .5 + curl * .3; w = width * mid
    b = [m.vert(c + p, mix(c0, c1, .55), 'x') for p in (s * w / 2, n * thick * .45, -s * w / 2, -n * thick * .45)]
    t = m.vert(at + d * length + curl, c1, 'x')
    for k in range(4): m.f.append((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k])); m.f.append((b[k], b[(k + 1) % 4], t))


def flow(m, at, d, n, length, width, thick, c0, c1, wave):
    """A ribbon of water: rises, dips and lifts again at its tip."""
    at, d, n = V(*at), V(*d).normalized(), V(*n).normalized(); s = d.cross(n).normalized(); n = s.cross(d).normalized(); loops = []
    for u, w, off in ((0, .62, 0), (.30, 1.0, .10), (.62, .74, -.02)):
        c = at + d * length * u + n * wave * off * 3; loops.append([m.vert(c + p, mix(c0, c1, u * u * 1.6 if u < .7 else 1), 'x') for p in (s * width * w / 2, n * thick / 2, -s * width * w / 2, -n * thick / 2)])
    t = m.vert(at + d * length + n * wave, c1, 'x')
    for a, b in zip(loops, loops[1:]):
        for k in range(4): m.f.append((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
    for k in range(4): m.f.append((loops[-1][k], loops[-1][(k + 1) % 4], t))


def strand(m, pts, r0, r1, c0, c1, sides=5, flat=1.0, swell=0.0):
    n = len(pts) - 1
    m.tube([(p, (r0 + (r1 - r0) * i / n + swell * math.sin(math.pi * i / n)), (r0 + (r1 - r0) * i / n + swell * math.sin(math.pi * i / n)) * flat, 'x', mix(c0, c1, i / n)) for i, p in enumerate(pts)], c0, 'x', sides, cap=(False, True))


def curve(p, n):
    """Smooth path through a few points."""
    p = [V(*q) for q in p]; out = []
    for i in range(n + 1):
        f = i / n * (len(p) - 1); k = min(int(f), len(p) - 2); t = f - k; a, b, c, d = p[max(0, k - 1)], p[k], p[k + 1], p[min(len(p) - 1, k + 2)]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out


def cone(m, at, d, length, r, c0, c1, sides=5):
    at, d = V(*at), V(*d).normalized(); m.tube([(at, r, r, 'x', c0), (at + d * length * .55, r * .62, r * .62, 'x', c0), (at + d * length, .004, .004, 'x', c1)], c0, 'x', sides, cap=(False, False))


def disc(m, at, look, r, thick, col, rim=None, sides=14):
    at, look = V(*at), V(*look).normalized(); m.tube([(at, r * .98, r * .98, 'x', rim or col), (at + look * thick, r, r, 'x', rim or col), (at + look * thick * 1.3, r * .84, r * .84, 'x', col)], col, 'x', sides)


# ---------------------------------------------------------------- River Serpent
S_HINGE = (0, -.30, 1.25)


def scales(up, i): return INK if up > .35 else INK2 if up > -.35 else BELLY


def serpent_head(m, r):
    # skull and snout
    loft(m, [(-.45, 0, .80, .80, .80), (0, 0, .93, .92, .92), (.55, .02, 1.02, .92, .88), (1.05, .08, 1.00, .84, .55), (1.45, .12, .84, .72, .38), (1.90, .10, .62, .50, .34), (2.50, .06, .52, .38, .30), (3.10, .05, .52, .40, .30), (3.55, .06, .54, .46, .32), (3.90, .02, .40, .36, .28), (4.08, -.02, .20, .18, .16)],
         lambda up, i: (INK if i < 5 else INK2) if up > .1 else INK2 if i > 2 and up > -.5 else BELLY2, 12, .82)
    m.tube([((0, .50, 1.75), .16, .10), ((0, .48, 2.6), .12, .10), ((0, .50, 3.35), .10, .06)], INK3, 'x', 6)      # nose ridge
    for x in (-1, 1):
        # brow: three swept strokes over the eye
        tuft(m, (x * .42, .62, 2.12), (x * .42, .34, -1), 1.85, .52, .26, INK, INK, (x * .28, .50, 0), (0, 1, .3), 1.0, .35)
        tuft(m, (x * .62, .46, 1.95), (x * .62, .20, -1), 1.55, .38, .20, INK2, WATER2, (x * .38, .28, 0), (x * .3, 1, 0), 1.0, .35)
        tuft(m, (x * .30, .74, 1.7), (x * .18, .62, -1), 1.3, .38, .20, INK, WATER, (0, .38, 0), (x * .2, 1, 0), 1.0, .5)
        # eye: gold in a black socket
        slant = Matrix.Rotation(math.radians(18), 3, 'X'); m.ball((x * .66, .33, 1.74), (.20, .26, .46), INK, 'x', 8, 4, rot=slant); m.ball((x * .76, .34, 1.80), (.14, .19, .36), EYE[:3] + (.25,), 'x', 8, 4, rot=slant); m.ball((x * .875, .34, 1.86), (.04, .17, .06), INK[:3] + (0,), 'x', 5, 3)
        # nostril flare and lip
        m.ball((x * .30, .42, 3.60), (.21, .17, .26), INK2, 'x', 7, 4); m.ball((x * .37, .46, 3.74), (.09, .07, .09), RED[:3] + (.3,), 'x', 5, 3)
        strand(m, curve([(x * .84, -.12, 1.35), (x * .64, -.22, 2.0), (x * .55, -.17, 2.8), (x * .55, -.24, 3.5), (x * .30, -.22, 3.98)], 7), .10, .08, BELLY, BONE, 5)
        for z, l, w in ((3.72, .52, .10), (3.40, .30, .07), (3.08, .26, .065), (2.76, .34, .075), (2.44, .24, .06), (2.14, .22, .06), (1.86, .20, .055)): cone(m, (x * (.42 if z > 3.6 else .50), -.22, z), (x * .10, -1, -.12), l, w, BONE, BONE, 4)
        # whiskers: long calligraphic lines
        strand(m, curve([(x * .48, .02, 3.62), (x * 1.25, .10, 4.15), (x * 2.05, .55, 3.70), (x * 2.35, .75, 2.55), (x * 2.10, .35, 1.35), (x * 2.45, .15, .30), (x * 3.05, .50, -.45)], 12), .085, .012, WATER, FOAM, 4)
        strand(m, curve([(x * .44, -.12, 3.45), (x * .95, -.45, 3.60), (x * 1.35, -.75, 2.90), (x * 1.30, -.65, 2.05), (x * 1.65, -.90, 1.40)], 8), .055, .010, INK, WATER, 4)
        # antlers
        main = curve([(x * .42, .70, 1.00), (x * .72, 1.35, .72), (x * .92, 2.00, .10), (x * 1.45, 2.65, -.55), (x * 1.55, 3.30, -1.35)], 8); strand(m, main, .20, .035, JADE, JADE2, 6)
        for k, d, l in ((2, (x * .35, .75, 1.0), .85), (4, (x * 1.0, .75, .35), 1.05), (5, (-x * .25, 1.0, .35), 1.10), (6, (x * 1.0, .25, -.45), .80)):
            a = main[k]; e = V(*d).normalized(); strand(m, [a, a + e * l * .5 + V(0, .10, 0), a + e * l + V(0, .32, -.05)], .125, .015, JADE, JADE2, 4)
        m.ball((x * .42, .74, 1.0), (.26, .17, .26), INK2, 'x', 7, 3)
        # moon scale behind the jaw
        disc(m, (x * .98, -.10, .62), (x, -.10, .10), .34, .07, FOAM[:3] + (.6,), GOLD); m.ball((x * 1.10, -.04, .66), (.03, .16, .16), GOLD[:3] + (.3,), 'x', 7, 3)
    # mane: ink underneath, water over it, foam at the tips
    for layer, (n, z, rad, l, w, c0, c1) in enumerate(((10, .75, .86, 1.9, .54, WATER, FOAM), (11, .35, .92, 2.25, .52, INK, WATER2), (11, -.05, .88, 2.6, .50, WATER, WATER2), (9, -.25, .80, 3.0, .46, INK2, FOAM))):
        for k in range(n):
            a = math.radians(-38 + 256 * (k + .5 * (layer % 2)) / (n - .5)); c, s = math.cos(a), math.sin(a); g = r.uniform(.82, 1.18)
            if layer in (0, 3): flow(m, (c * rad, s * rad, z), (c * .60, s * .60 + .12, -1), (c, s + .15, 0), l * g * 1.1, w * 1.05, .20, c0, c1, .52 * g)
            else: tuft(m, (c * rad, s * rad, z), (c * .56, s * .56 + .10, -1), l * g, w, .20, c0, c1, (c * .15, .55 + .25 * s + r.uniform(-.15, .15), 0), (c, s, 0), .95)
    for k in range(5): tuft(m, (0, .78 - .02 * k, 1.35 - k * .38), (0, .85, -1), 1.05 + .16 * k, .30, .16, INK, WATER2, (0, .30, -.25), (1, 0, 0))      # crest
    for x in (-1, 1):
        for k in range(3): tuft(m, (x * (.62 + .10 * k), -.42 - .10 * k, .95 - .30 * k), (x * .55, -.45, -1), 1.15 + .2 * k, .36, .16, INK2, FOAM, (0, -.12, -.1), (x, -.5, 0))


def serpent_jaw(m, r):
    """Pivot at the hinge, points forward."""
    loft(m, [(-.25, 0, .55, .16, .34), (.15, -.02, .74, .14, .40), (.70, -.06, .56, .10, .32), (1.40, -.08, .45, .08, .26), (2.05, -.05, .44, .10, .24), (2.45, .00, .34, .08, .22), (2.62, .04, .15, .05, .12)], lambda up, i: RED[:3] + (.4,) if up > .5 else INK2 if up > -.5 else BELLY, 10, .85)
    strand(m, [V(0, .12, .3), V(0, .20, 1.1), V(0, .15, 1.75), V(0, .30, 2.15)], .20, .05, RED, srgb('f0644c'), 6, .45)      # tongue
    for x in (-1, 1):
        for z, l, w in ((2.32, .46, .09), (1.98, .24, .06), (1.62, .24, .06), (1.26, .22, .055), (.90, .20, .055)): cone(m, (x * (.27 if z > 2.2 else .39), .02, z), (x * .12, 1, -.05), l, w, BONE, BONE, 5)
        for k in range(3): tuft(m, (x * (.52 - .05 * k), -.16, .35 + .42 * k), (x * .55, -.75, -.75), .75 - .06 * k, .26, .12, INK, WATER2, (0, -.1, -.15), (x, 0, .3))
    for k in range(5): x = (k - 2) * .13; tuft(m, (x, -.16, 2.30 - abs(x) * .8), (x * 1.6, -1, -.45), 1.25 - abs(x) * 1.6, .20, .12, INK, FOAM if k % 2 else WATER2, (x, -.10, -.30), (0, .3, 1))      # beard


def serpent_body(m, r):
    loft(m, [(-.85, 0, .80, .80, .76), (-.50, 0, .92, .91, .84), (0, 0, .95, .95, .87), (.50, 0, .92, .91, .84), (.85, 0, .80, .80, .76)], lambda up, i: INK if up > .2 else INK2 if up > -.45 else BELLY, 14)
    for row in range(4):      # shingled scales over the back and sides, each with a lighter lip
        z = .72 - row * .42
        for k in range(8):
            a = math.radians(-12 + 204 * (k + (.5 if row % 2 else 0)) / 7.5)
            if a > math.radians(196): continue
            c, s = math.cos(a), math.sin(a); tuft(m, (c * .86, s * .86, z), (c * .20, s * .20, -1), .74, .50, .13, INK if row % 2 else INK2, WATER if (k + row) % 5 == 0 else INK3, (c * .03, s * .03, 0), (c, s, 0), 1.0)
    for k in range(4): z = .66 - k * .42; m.tube([((x, -.60 - .33 * (1 - (x / .62) ** 2), z), .10, .24) for x in (-.62, -.32, 0, .32, .62)], BELLY if k % 2 else BELLY2, 'x', 5)      # belly plates
    for k, (z, l) in enumerate(((.62, 1.15), (.20, 1.30), (-.22, 1.15))): tuft(m, (0, .80, z), (0, .95, -1), l, .52, .16, INK, WATER2 if k % 2 else FOAM, (0, .30, -.35), (1, 0, 0), .85)
    for x in (-1, 1):
        for z in (.45, -.15): tuft(m, (x * .24, .82, z), (x * .35, .80, -1), .85, .34, .12, WATER, FOAM, (x * .12, .20, -.2), (1, -x * .4, 0), .85)


def serpent_claw(m, r):
    m.ball((0, -.05, 0), (.36, .40, .42), INK, 'x', 8, 5)
    strand(m, [V(0, 0, 0), V(0, -.38, -.14), V(0, -.78, -.30)], .34, .19, INK, INK2, 7); strand(m, [V(0, -.70, -.32), V(0, -1.05, -.06), V(0, -1.44, .16)], .22, .13, INK2, INK, 7)
    m.ball((0, -1.48, .18), (.24, .17, .26), INK, 'x', 7, 4)
    for x, z, sx in ((-.17, .30, -.55), (0, .38, 0), (.17, .30, .55)):
        k = V(x + sx * .22, -1.46, z + .26); strand(m, [V(x * .8, -1.48, z - .08), k, k + V(sx * .12, -.14, .14)], .11, .085, INK2, INK, 5); strand(m, [k + V(sx * .10, -.10, .10), k + V(sx * .20, -.20, .30), k + V(sx * .22, -.40, .36)], .085, .006, BONE, JADE, 5)
    strand(m, [V(0, -1.46, .04), V(0, -1.52, -.22), V(0, -1.74, -.34)], .09, .006, BONE, JADE, 5)
    for k in range(4): tuft(m, ((k % 2 - .5) * .2, -.45 - .10 * k, -.32), ((k % 2 - .5) * .5, .15 - .22 * k, -1), 1.0 - .12 * k, .30, .12, INK if k % 2 else WATER, FOAM if k % 2 == 0 else WATER2, (0, .22, 0), (1, 0, 0))
    for x in (-1, 1): tuft(m, (x * .26, -.12, .05), (x * .3, -.55, -1), .8, .36, .10, INK2, INK3, (0, .1, 0), (x, 0, 0))


def serpent_tail(m, r):
    path = [(.35, 0, .80), (0, 0, .80), (-.70, .02, .64), (-1.40, .08, .46), (-2.10, .20, .29), (-2.70, .38, .15), (-3.05, .52, .05)]
    loft(m, [(z, y, w, w, w * .95) for z, y, w in path], lambda up, i: INK if up > .1 else INK2 if up > -.5 else BELLY, 10)
    for k in range(6):
        z = .10 - k * .46; w = .72 - k * .105; tuft(m, (0, .05 * k + w * .9, z), (0, .95, -1), 1.15 - k * .06, .44 - k * .03, .14, INK, WATER2 if k % 2 else FOAM, (0, .28, -.3), (1, 0, 0), .85)
        for x in (-1, 1): tuft(m, (x * w * .8, .05 * k + w * .3, z), (x * .25, .20, -1), .75, .40, .10, INK2, INK3, (0, 0, 0), (x, .4, 0), 1.0)
    # the fin: breaking wave, big crest above, smaller below
    for i, (dy, dz, l, w, cy, cz) in enumerate(((1.0, -.55, 2.1, .62, .15, -1.05), (.80, -.85, 2.3, .56, .35, -.75), (.45, -1, 2.35, .52, .75, -.35), (.10, -1, 2.1, .46, .65, 0), (-.30, -1, 1.8, .44, .35, 0), (-.75, -1, 1.45, .42, .05, -.25))):
        for x in (-1, 1): tuft(m, (x * .05, .30 + .03 * i, -2.25 - .06 * i), (x * .10, dy, dz), l, w, .15, INK if i % 2 else WATER, FOAM if i % 2 == 0 else WATER2, (x * .10, cy, cz), (1, 0, 0), .95)


# ---------------------------------------------------------------- Moon Devourer
W_HINGE = (0, .02, 1.95)


def fur(m, r, rows, sweep, c0, c1, droop=-.25, lo=-180, hi=180, thick=.20):
    """Rings of tufts round a z-aligned body. rows: (z, y, half width, up, down, count, length, width)."""
    for i, (z, y, rx, up, dn, n, l, w) in enumerate(rows):
        for k in range(n):
            a = math.radians(lo + (hi - lo) * (k + (.5 if i % 2 else 0) + .25) / n); c, s = math.cos(a), math.sin(a); g = r.uniform(.8, 1.25); top = s > .55
            n_ = V(c / rx, s / (up if s > 0 else dn), 0).normalized()
            ca, cb = (INK, INK) if top and (k + i) % 4 else (c0, INK) if r.random() < .22 else (c0, c1) if r.random() < .5 else (c0, c0)
            tuft(m, (c * rx * .92, y + s * (up if s > 0 else dn) * .92, z + r.uniform(-.22, .16)), (n_.x * .36 + r.uniform(-.08, .08), n_.y * .36 + (droop + r.uniform(-.16, .10)) * (1 - abs(s)), -1 * sweep), l * g, w * r.uniform(.85, 1.15), thick, ca, cb, (0, (.22 if top else -.28) * l, 0), tuple(n_), .95)


def coat(up, i): return INK2 if up > .8 else FUR if up > -.55 else FUR2


def wolf_chest(m, r):
    loft(m, [(-2.0, .05, .95, 1.10, 1.05), (-1.3, .05, 1.15, 1.35, 1.35), (-.4, .08, 1.28, 1.55, 1.60), (.5, .10, 1.32, 1.62, 1.70), (1.2, .12, 1.15, 1.42, 1.55), (1.75, .15, .80, 1.05, 1.05), (2.0, .15, .45, .60, .60)], coat, 14)
    fur(m, r, [(1.35, .12, 1.06, 1.36, 1.45, 15, 1.75, .52), (.75, .10, 1.26, 1.56, 1.64, 18, 1.85, .54), (.10, .08, 1.28, 1.56, 1.64, 18, 1.85, .52), (-.55, .06, 1.24, 1.50, 1.54, 17, 1.75, .50), (-1.15, .05, 1.12, 1.32, 1.32, 15, 1.60, .46)], 1, FUR, FUR2)
    for k in range(9): z = 1.35 - k * .40; tuft(m, ((k % 2 - .5) * .28, 1.42 + .12 * math.sin(k * .5), z), ((k % 2 - .5) * .3, .85, -1), 1.45 + .25 * (k % 3), .50, .24, INK, INK if k % 3 else INK3, (0, .15, -.35), (1, .2, 0), .9)      # hackles
    # the eclipse in its chest
    c, look = V(0, -.70, 1.62), V(0, -.06, 1)
    for k in range(14):
        a = 2 * math.pi * k / 14; o = V(math.cos(a), math.sin(a), 0); tuft(m, c + o * .72 + V(0, 0, .05), (o.x, o.y, -.25), .95 + .25 * (k % 2), .44, .18, FUR if k % 2 else INK2, FUR2 if k % 2 else INK, (0, -.10, -.35), (0, 0, 1), .95)
    disc(m, c + V(0, 0, .02), look, .86, .22, GOLD[:3] + (.5,), GOLD, 20); disc(m, c + V(0, -.02, .20), look, .72, .12, INK, INK, 20); disc(m, c + V(.10, .06, .33), look, .50, .03, srgb('0c0a10', .0), srgb('0c0a10', .0), 18)


def wolf_hips(m, r):
    loft(m, [(1.5, .10, .92, 1.02, .95), (.8, .08, 1.02, 1.15, 1.00), (0, .05, 1.08, 1.20, .98), (-.7, .02, 1.05, 1.15, .98), (-1.2, .02, .78, .88, .80), (-1.5, .05, .40, .45, .42)], coat, 13)
    fur(m, r, [(1.15, .10, .96, 1.06, .95, 14, 1.45, .46), (.50, .07, 1.04, 1.16, .98, 15, 1.55, .48), (-.15, .05, 1.06, 1.18, .98, 15, 1.45, .46), (-.75, .03, 1.0, 1.10, .94, 13, 1.25, .42)], 1, FUR, FUR2)
    for k in range(6): tuft(m, ((k % 2 - .5) * .24, 1.05, 1.05 - k * .40), ((k % 2 - .5) * .3, .75, -1), 1.15 + .2 * (k % 2), .42, .20, INK, INK if k % 2 else INK3, (0, .10, -.3), (1, .2, 0), .9)


def wolf_head(m, r):
    loft(m, [(-.35, -.10, .75, .85, .85), (.30, -.02, .78, .82, .85), (.95, .12, .80, .78, .74), (1.45, .26, .84, .70, .52), (1.90, .30, .74, .62, .32), (2.25, .26, .50, .44, .28), (2.65, .20, .37, .32, .24), (3.05, .16, .34, .28, .22), (3.30, .14, .28, .24, .18), (3.42, .12, .14, .12, .10)],
         lambda up, i: INK2 if up > .75 and i > 2 else FUR if up > -.3 else FUR2, 12, .9)
    m.ball((0, .32, 3.36), (.17, .13, .15), INK, 'x', 7, 4)
    # ruff, three sweeping layers
    for i, (z, n, rad, l, w) in enumerate(((1.15, 14, .80, 1.45, .60), (.65, 15, .84, 1.75, .64), (.10, 15, .82, 1.90, .62))):
        for k in range(n):
            a = 2 * math.pi * (k + .5 * (i % 2)) / n; c, s = math.cos(a), math.sin(a); top = s > .5
            low = max(0, -s); tuft(m, (c * rad * .9, .08 + s * rad * .92, z), (c * .85, s * .62 - .08, -1), l * r.uniform(.85, 1.25) * (1 - .52 * low), w * .82, .20, INK if top else FUR, INK if top or r.random() < .25 else FUR if k % 2 else FUR2, (0, .15 * s - .20 * (1 - low), -.10), (c, s, 0), .95)
    for x in (-1, 1):
        # ears: tall, laid slightly back
        e = V(x * .52, .82, 1.45)
        for o, s, c0, c1 in ((V(0, 0, 0), 1.0, INK, INK), (V(-x * .02, -.02, .07), .72, FUR3[:3] + (0,), INK2)):
            tuft(m, e + o, (x * .42, 1, -.38), 1.45 * s, .74 * s, .20, c0, c1, (x * .06, .10, -.25), (x * .25, .35, 1), .74)
        # cheeks
        for k, (y, l) in enumerate(((.30, 1.05), (.05, 1.15), (-.18, 1.0))): tuft(m, (x * .70, y, 1.75 - .10 * k), (x * .75, -.18 - .20 * k, -1), l, .42, .16, FUR, INK if k == 1 else FUR2, (0, -.10, 0), (x, 0, .3), .95)
        # brow stroke and burning eye
        tuft(m, (x * .20, .60, 2.45), (x * .55, .38, -1), 1.45, .40, .22, INK, INK, (x * .14, .20, 0), (x * .3, 1, .3), 1.0, .4)
        slant = Matrix.Rotation(math.radians(24), 3, 'X') @ Matrix.Rotation(math.radians(x * 14), 3, 'Y'); m.ball((x * .53, .38, 2.04), (.14, .19, .42), INK, 'x', 8, 4, rot=slant); m.ball((x * .61, .385, 2.08), (.11, .125, .32), RED[:3] + (0,), 'x', 8, 4, rot=slant); m.ball((x * .70, .39, 2.12), (.035, .06, .06), EYE[:3] + (0,), 'x', 5, 3)
        tuft(m, (x * .62, .44, 1.78), (x * .55, .16, -1), 1.05, .26, .12, INK, INK, (0, -.10, 0), (x, .2, 0), .9)      # ink running back from the eye
        # muzzle stripe, lips, fangs
        tuft(m, (x * .20, .38, 3.15), (x * .18, .10, -1), 1.05, .20, .10, INK2, INK, (0, .08, 0), (x * .4, 1, 0), 1.0)
        strand(m, curve([(x * .66, .00, 1.75), (x * .47, -.08, 2.25), (x * .35, -.05, 2.75), (x * .30, -.07, 3.15), (x * .12, -.02, 3.40)], 6), .06, .045, INK, INK, 5)
        for z, l, w, o in ((3.18, .52, .085, .25), (2.92, .20, .05, .31), (2.66, .24, .055, .33), (2.38, .22, .055, .40), (2.12, .20, .05, .48)): cone(m, (x * o, -.04, z), (x * .06, -1, -.10), l, w, BONE, BONE, 5)
    for k in range(5): tuft(m, ((k % 2 - .5) * .22, .92 - .04 * k, 1.55 - .42 * k), ((k % 2 - .5) * .35, .80, -1), 1.15 + .12 * k, .40, .20, INK, INK, (0, .15, -.25), (1, .2, 0), .9)


def wolf_jaw(m, r):
    loft(m, [(-.30, -.06, .50, .12, .24), (.10, -.10, .54, .12, .26), (.50, -.12, .36, .10, .20), (.95, -.12, .27, .09, .17), (1.22, -.10, .20, .08, .13), (1.34, -.08, .09, .05, .07)], lambda up, i: RED[:3] + (.4,) if up > .5 else FUR if up > -.6 else FUR2, 10, .9)
    strand(m, [V(0, .02, .05), V(0, .06, .55), V(0, .02, .95), V(0, .08, 1.18)], .15, .05, RED, srgb('f0644c'), 6, .4)
    for x in (-1, 1):
        for z, l, w, o in ((1.16, .42, .07, .15), (.90, .18, .045, .23), (.66, .18, .045, .28), (.42, .18, .045, .34)): cone(m, (x * o, -.04, z), (x * .08, 1, -.05), l, w, BONE, BONE, 5)
        for k in range(3): tuft(m, (x * (.42 - .08 * k), -.22, .10 + .32 * k), (x * .5, -.65, -1), .85 - .14 * k, .30, .13, FUR, INK if k == 1 else FUR2, (0, -.08, 0), (x, -.4, 0), .95)
    for k in range(3): tuft(m, ((k - 1) * .10, -.24, .95 - .20 * k), ((k - 1) * .3, -.80, -1), .72, .24, .12, FUR2, INK, (0, -.05, -.1), (0, -1, .3), .95)


def limb(m, r, rings, rows, c0, c1, col):
    """Leg part hanging down from the pivot. rings: (y, z, half width, half depth). rows: (y, z, rx, rz, count, length, width)."""
    m.tube([((0, y, z), w, d, 'x', col(i)) for i, (y, z, w, d) in enumerate(rings)], FUR, 'x', 10)
    for i, (y, z, rx, rz, n, l, w) in enumerate(rows):
        for k in range(n + 4):      # all the way round, longest behind
            a = 2 * math.pi * (k + .5 * (i % 2)) / (n + 4) + r.uniform(-.1, .1); c, s = math.cos(a), math.sin(a); back = max(0, -s)
            tuft(m, (c * rx * .92, y + r.uniform(-.08, .08), z + s * rz * .92), (c * .22, -1, -.10 - .55 * back), l * r.uniform(.8, 1.2) * (.62 + .53 * back), w, .13, c0, INK if back > .8 or r.random() < .22 else c0 if k % 2 else c1, (-c * .05, 0, -.12 * l), (c, 0, s), 1.0, .4)


def wolf_thigh(m, r):
    limb(m, r, [(.55, .05, .30, .40), (.30, .04, .54, .76), (-.10, .04, .62, .88), (-.65, .06, .56, .78), (-1.25, .06, .42, .54), (-1.85, .02, .30, .36), (-2.40, 0, .25, .28)],
         [(.10, .04, .60, .84, 8, 1.35, .44), (-.45, .05, .58, .82, 8, 1.35, .42), (-1.0, .06, .48, .64, 7, 1.15, .36), (-1.55, .03, .35, .44, 6, .90, .30)], FUR, FUR2, lambda i: FUR if i < 6 else FUR2)
    for x in (-1, 1): tuft(m, (x * .60, .12, .42), (x * .02, -1, -.32), 1.8, .32, .16, INK, INK, (0, 0, -.25), (x, 0, .2), 1.0, .2); tuft(m, (x * .64, -.30, -.10), (0, -1, -.25), 1.4, .24, .14, INK2, INK, (0, 0, -.2), (x, 0, 0), 1.0, .2)      # ink strokes along the muscle


def wolf_shin(m, r):
    limb(m, r, [(.24, 0, .24, .28), (-.05, 0, .30, .36), (-.60, -.03, .25, .30), (-1.40, -.02, .175, .20), (-2.05, .01, .20, .23), (-2.30, .02, .19, .22)],
         [(.02, 0, .29, .35, 5, 1.0, .30), (-.55, -.03, .26, .30, 5, .85, .26), (-1.15, -.02, .20, .23, 4, .65, .22)], FUR, INK3, lambda i: (FUR, FUR, FUR2, INK3, INK2, INK2)[i])


def wolf_paw(m, r):
    m.tube([((0, .22, -.04), .22, .25, 'x', INK2), ((0, 0, 0), .30, .33, 'x', INK2), ((0, -.24, .10), .42, .46, 'x', INK)], INK2, 'x', 9); m.ball((0, -.34, .18), (.50, .21, .56), INK, 'x', 10, 5)
    for k, x in enumerate((-.36, -.13, .13, .36)):
        z = .62 if k in (1, 2) else .46; m.ball((x, -.37, z), (.155, .18, .26), INK2, 'x', 7, 4); strand(m, [V(x * 1.05, -.34, z + .14), V(x * 1.12, -.30, z + .38), V(x * 1.18, -.53, z + .60)], .085, .006, BONE, BONE, 5)
    for k in range(7): a = math.radians(150 + 240 * k / 6); c, s = math.cos(a), math.sin(a); tuft(m, (c * .28, .10, s * .30), (c * .5, -.75, s * .6 - .15), .50, .28, .10, FUR2, INK, (0, 0, -.08), (c, 0, s), .95)


def wolf_tail(m, r):
    loft(m, [(.20, 0, .30, .30, .30), (-.20, 0, .42, .42, .42), (-.90, .02, .56, .56, .54), (-1.60, .06, .50, .50, .48), (-2.20, .10, .30, .30, .28), (-2.40, .12, .12, .12, .12)], lambda up, i: INK2 if up > .6 else FUR if i < 4 else FUR2, 10)
    fur(m, r, [(.05, 0, .36, .36, .36, 8, .95, .44), (-.45, .01, .50, .50, .48, 10, 1.10, .50), (-1.00, .03, .56, .56, .54, 10, 1.10, .50), (-1.55, .06, .50, .50, .48, 9, 1.10, .46), (-2.00, .09, .36, .36, .34, 7, 1.05, .40)], 1, FUR, FUR2, -.10, thick=.16)


# ---------------------------------------------------------------- build
KITS = dict(
    Serpent=dict(Head=serpent_head, Jaw=serpent_jaw, Body=serpent_body, Claw=serpent_claw, Tail=serpent_tail),
    Wolf=dict(Chest=wolf_chest, Hips=wolf_hips, Head=wolf_head, Jaw=wolf_jaw, Thigh=wolf_thigh, Shin=wolf_shin, Paw=wolf_paw, Tail=wolf_tail))
SOCKETS = dict(      # where parts join, in the space of the part named first
    Serpent=dict(HeadJaw=S_HINGE),
    Wolf=dict(HeadJaw=W_HINGE, ChestNeck=(0, .70, 1.45), ChestHips=(0, -.10, -3.00), ChestLeg=(.92, -.60, .80), HipsLeg=(.78, -.25, -.55), HipsTail=(0, .55, -1.25)))
kind = sys.argv[sys.argv.index('--kind') + 1]; only = sys.argv[sys.argv.index('--only') + 1].split(',') if '--only' in sys.argv else None
reset(); parts = {}
for i, (n, fn) in enumerate(KITS[kind].items()):
    if only and n not in only and '--preview' not in sys.argv: continue
    m = Mesh(); fn(m, random.Random(i * 11 + 5)); ob = m.build(kind + n); parts[n] = ob; export(kind + n, [ob]); ob.hide_render = True
    lo = [min(c) for c in zip(*(v.co for v in ob.data.vertices))]; hi = [max(c) for c in zip(*(v.co for v in ob.data.vertices))]
    print('EXPORTED size', kind + n, 'tris', sum(len(p.vertices) - 2 for p in ob.data.polygons), 'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f' % (-hi[0], -lo[0], lo[2], hi[2], -hi[1], -lo[1]))
print('EXPORTED sockets', kind, SOCKETS[kind])

if '--preview' in sys.argv:
    out = sys.argv[sys.argv.index('--preview') + 1]; import subprocess
    def place(n, p, pitch=0, yaw=0, roll=0, s=1.0, flip=False, parent=None):
        o = parts[n].copy(); bpy.context.scene.collection.objects.link(o); o.hide_render = False
        t = Matrix.Translation(B(p)) @ PYR(-pitch, yaw, roll).to_4x4() @ Matrix.Scale(s, 4); o.matrix_world = (parent @ t if parent else t); return o.matrix_world.copy(), o
    def shoot(name, views, target, dist, size=620):
        fs = []
        for i, (yaw, pitch) in enumerate(views): f = f'{out}/_{name}{i}.png'; preview(f, [None], target, dist, yaw, pitch, size, 1); fs.append(f)
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error'] + sum((['-i', f] for f in fs), []) + ['-filter_complex', f'hstack=inputs={len(fs)}', '-frames:v', '1', f'{out}/{name}.png']); [os.remove(f) for f in fs]
    VIEWS = ((180, 6), (270, 6), (215, 16)); bpy.context.scene.display.shading.show_backface_culling = True; shown = []
    def clear():
        while shown: bpy.data.objects.remove(shown.pop())
    def put(*a, **k): t, o = place(*a, **k); shown.append(o); return t
    if kind == 'Serpent':
        h = put('Head', (0, 0, 0)); put('Jaw', S_HINGE, -24, parent=h); shoot('serpent_head', VIEWS, (0, .8, .7), 14); clear()
        for i, n in enumerate(('Body', 'Claw', 'Tail')): put(n, (0, (0, 1.0, 0)[i], (4.2, 0.6, -2.4)[i]))
        shoot('serpent_parts', ((270, 6), (235, 20)), (0, .3, -.4), 14, 900); clear()
        pts = [V(math.sin(i * .34) * 2.6, 2.6 + 1.7 * math.sin(i * .42 + .9), 9 - i * 1.22) for i in range(16)]
        def ang(d): return math.degrees(math.asin(d.normalized().y)), math.degrees(math.atan2(d.x, d.z))
        for i in range(15): p, y = ang(pts[i] - pts[i + 1]); put('Body', (pts[i] + pts[i + 1]) / 2, p, y, s=1.0 if i < 9 else 1 - (i - 8) * .035)
        p, y = ang(pts[0] - pts[1]); h = put('Head', pts[0], p * .3, y); put('Jaw', S_HINGE, -22, parent=h); p, y = ang(pts[14] - pts[15]); put('Tail', pts[15], p, y, s=.82)
        for i in (2, 8):
            for x in (-1, 1): put('Claw', pts[i] + V(x * .85, -.35, 0), 0, 0, x * -24)
        shoot('serpent_all', ((270, 8), (215, 14)), (0, 3, 0), 44, 1000)
    else:
        c0 = (0, 4.75, 0); c = put('Chest', c0); hp = put('Hips', V(*c0) + V(*SOCKETS['Wolf']['ChestHips'])); hd = put('Head', SOCKETS['Wolf']['ChestNeck'], 4, parent=c); put('Jaw', W_HINGE, -18, parent=hd)
        for x in (-1, 1):
            for base, s, sw in ((c, 'ChestLeg', (16, -8)[x > 0]), (hp, 'HipsLeg', (26, 6)[x > 0])):
                j = V(*SOCKETS['Wolf'][s]); j.x *= x; bend = 20 if s == 'ChestLeg' else 40; t = put('Thigh', j, sw + bend * .4, parent=base); q = put('Shin', (0, -2.15, 0), -bend, parent=t); put('Paw', (0, -2.2, 0), bend * .6 - sw, parent=q)
        t = put('Tail', SOCKETS['Wolf']['HipsTail'], -14, parent=hp); t = put('Tail', (0, .1, -2.0), -14, s=.86, parent=t); put('Tail', (0, .1, -2.0), -16, s=.8, parent=t)
        shoot('wolf_all', ((180, 4), (270, 4), (215, 14)), (0, 3.8, -1.2), 24, 760); clear()
        hd = put('Head', (0, 0, 0)); put('Jaw', W_HINGE, -24, parent=hd); shoot('wolf_head', VIEWS, (0, .3, .9), 11); clear()
        for n, p in (('Thigh', (0, 2, 4)), ('Shin', (0, 2, 2.2)), ('Paw', (0, .4, .4)), ('Tail', (0, .6, -1.4))): put(n, p)
        shoot('wolf_parts', ((270, 6), (225, 14)), (0, .6, .6), 13, 900)
