"""The soldiers made in Tripo: which bone every part of each model follows, and where our bones are inside it. All numbers are measured on the untouched models."""
import math, numpy as np, tripo
from bloomrig import Mesh, srgb
from tripo import tone


def turned(deg): a = math.radians(deg); return (math.sin(a), 0, math.cos(a))


def sides(f): return {k: v for s, x in (('Left', -1), ('Right', 1)) for k, v in f(s, x).items()}


def pick(rig, p, rules, base='Hips'):
    """rules: [(bone, mask)], later ones win."""
    n = list(rig.bones); out = np.full(len(p), n.index(base))
    for b, m in rules: out[m] = n.index(b)
    return out


def along(p, a, b): a, b = np.array(a, float), np.array(b, float); d = b - a; u = np.clip((p - a) @ d / d.dot(d), 0, 1); return u, np.linalg.norm(p - a - u[:, None] * d, axis=1)


def arm(p, mask, side, j, pose, sleeve=None):
    """Rules for one arm. j: shoulder, elbow, wrist, fingertips. sleeve: what hangs from the upper arm although it is further down."""
    w, _, _ = tripo.chain(p, j, [.01, .01]); k = np.argmax(np.stack(w), 0)
    if sleeve is not None: k = np.where(sleeve & (k == 1), 0, k)
    pose.update({side + 'UpperArm': (j[0], j[1]), side + 'LowerArm': (j[1], j[2]), side + 'Hand': (j[2], j[3])}); return [(side + b, mask & (k == i)) for i, b in enumerate(('UpperArm', 'LowerArm', 'Hand'))]


def ashigaru(rig):
    pose = {}
    def leg(s, x): a = math.radians(20) * x; return {s + 'UpperLeg': ((x * .10, .88, 0), (x * .19, .47, .02)), s + 'LowerLeg': ((x * .19, .47, .02), (x * .28, .09, -.01)), s + 'Foot': ((x * .28, .09, -.01), (x * .28 + .14 * math.sin(a), .02, -.01 + .14 * math.cos(a)))}
    pose.update(sides(leg))
    def who(p):
        x, y, z = p.T; ax = abs(x); r = [('Chest', y > 1.02), ('Head', (y > 1.50) | ((ax < .10) & (y > 1.44) & (z > -.09)))]
        edge = np.interp(y, [.74, .76, .80, .84, .88, .92, .95, 1.0, 1.06, 1.12, 1.18, 1.24, 1.30, 1.42], [.25, .25, .236, .252, .262, .262, .256, .205, .180, .188, .183, .165, .158, .155]) + np.interp(y, [.90, .95], [.8, 0]) * (.14 - z)
        for s, k in (('Left', -1), ('Right', 1)):
            r += arm(p, (x * k > edge) & (y > .735) & (y < 1.46), s, [(k * .205, 1.35, -.02), (k * .30, 1.08, 0), (k * .315, .86, .13), (k * .30, .76, .16)], pose, (z < .05) & (y < 1.08))
            r += [(s + 'UpperLeg', (x * k > 0) & (y < .68) & ~((z < -.125) & (y > .50))), (s + 'LowerLeg', (x * k > 0) & (y < .43)), (s + 'Foot', (x * k > 0) & (y < .125))]
        return pick(rig, p, r)
    def colour(p, c, b):      # ink soldiers: grey cloth, so that they never look like the girl
        l = c @ np.array((.3, .55, .15)); red = c[:, 0] - c[:, 1:].max(1); d = tone(c, 1.25, .6, (.95, .96, 1.10)); d = np.where((b == 'Head')[:, None] & (p[:, 1] > 1.53)[:, None], tone(c, 1.05, 1.2), d); return np.where((red > .22)[:, None], tone(c, 1.05, 1.25), d)
    spear = tripo.tool('Spear', rig, 320, 2.25, (.9, .6 - .75, 0), .5)
    return [tripo.soldier('Ashigaru', rig, who, pose, 2100, 1.76, 1.76, colour, 1.20), spear]


def oni(rig):
    f, pose = turned(-10), {}
    pose.update(Hips=((-.02, .80, 0), (-.02, .90, 0), f), Chest=((-.03, 1.02, -.02), (-.04, 1.25, 0), f), Head=((-.06, 1.28, .02), (-.06, 1.51, .02), turned(-6)))
    legs = dict(Left=((-.16, .80, 0), (-.28, .42, .02), (-.453, .09, .03), -35), Right=((.10, .80, 0), (.22, .42, .05), (.41, .09, .05), 28))
    for s, (h, k, a, d) in legs.items(): pose.update({s + 'UpperLeg': (h, k), s + 'LowerLeg': (k, a), s + 'Foot': (a, (a[0] + .14 * math.sin(math.radians(d)), .02, a[2] + .14 * math.cos(math.radians(d))))})
    def who(p):
        x, y, z = p.T; r = [('Chest', y > .90)]
        r += arm(p, (x > np.interp(y, [.90, .95, 1.02, 1.1, 1.2], [.37, .308, .24, .25, .24])) & (y > .5) & (y < 1.29), 'Right', [(.25, 1.20, 0), (.44, .97, .06), (.515, .80, .14), (.51, .62, .20)], pose)
        r += arm(p, (x < np.interp(y, [.90, .95, 1.02], [-.40, -.302, -.300])) & (y > .5) & (y < 1.27), 'Left', [(-.29, 1.20, -.10), (-.43, .95, -.10), (-.52, .79, -.03), (-.585, .60, .05)], pose)
        r += [('Head', (y > 1.42) | ((y > 1.30) & (z > .02)) | ((y > 1.12) & (z > .155) & (x < .16)) | ((x < -.22) & (z > .085) & (y > 1.14)) | ((y > 1.16) & (x < -.24) & (z > -.12) & (y > 1.30 - (x + .24)) ))]
        for s, (h, k, a, _) in legs.items():
            u, d = along(p, k, a); r += [(s + 'LowerLeg', (d < np.interp(y, [.18, .32], [.075, .112])) & (y < .37)), (s + 'Foot', (y < .125) & ((x < 0) == (s == 'Left')))]
        return pick(rig, p, r)
    club = Mesh(); wood, gold, dark = srgb('5a3a28'), srgb('e0a83a'), srgb('3a2a26')      # Tripo made a plank of it
    ring = lambda y, r: ((.9, .6 + y, 0), r, r, 'Weapon')
    club.tube([ring(-.40, .028), ring(-.37, .046), ring(-.33, .032)], gold, sides=8); club.tube([ring(-.33, .030), ring(.18, .036)], dark, sides=8); club.tube([ring(.16, .050), ring(.22, .056)], gold, sides=8); club.tube([ring(.20, .055), ring(.40, .098), ring(.80, .128), ring(1.02, .134), ring(1.08, .100)], wood, sides=8)
    for i in range(4):
        for k in range(6): a = 2 * math.pi * (k + i * .5) / 6; q = .092 + i * .014; club.ball((.9 + math.cos(a) * q, .6 + .42 + i * .17, math.sin(a) * q), .030, gold, 'Weapon', 5, 3)
    tripo.legs(club, srgb('4a3a36'), 1.0)
    return [tripo.soldier('Oni', rig, who, pose, 3600, 1.9, 1.95, lambda p, c, b: tone(c, 1.0, 1.15), 1.12), club.build('Club', rig)]


def general(rig):
    f, pose = turned(-21), {}
    pose.update(Hips=((-.21, 1.15, .11), (-.20, 1.27, .10), f), Chest=((-.18, 1.40, .06), (-.13, 1.72, .0), f), Head=((-.11, 1.81, -.02), (-.11, 2.05, -.02), turned(-14)))
    legs = dict(Left=((-.32, 1.10, .05), (-.40, .50, -.10), (-.435, .115, -.14), -40), Right=((-.10, 1.10, .15), (.19, .50, .20), (.28, .115, .21), 14))
    for s, (h, k, a, d) in legs.items(): pose.update({s + 'UpperLeg': (h, k), s + 'LowerLeg': (k, a), s + 'Foot': (a, (a[0] + .14 * math.sin(math.radians(d)), .02, a[2] + .14 * math.cos(math.radians(d))))})
    def who(p):
        x, y, z = p.T; s = x * .93 + z * .36; r = [('Chest', y > 1.33)]
        r += arm(p, (s > np.where(y > 1.52, .085, .14)) & (y > 1.27) & (y < 1.87) & ~((y > 1.30) & (y < 1.5) & (x < .09)), 'Right', [(.12, 1.68, .08), (.42, 1.68, .25), (.61, 1.69, .35), (.74, 1.70, .43)], pose, y < 1.62)
        r += arm(p, (s < np.where(y > 1.29, -.342, -.52)) & (y > 1.18) & (y < 1.87), 'Left', [(-.42, 1.68, -.15), (-.52, 1.45, -.10), (-.46, 1.33, .02), (-.38, 1.28, .14)], pose, z < -.10)
        r += [('Head', (y > 1.875) | ((y > 1.78) & (x > -.21) & (x < .02) & (z > -.14) & (z < .08)))]
        for n, (h, k, a, _) in legs.items(): u, d = along(p, k, a); r += [(n + 'LowerLeg', (d < .078) & (y < .40)), (n + 'Foot', (y < .135) & ((x < -.05) == (n == 'Left')))]
        return pick(rig, p, r)
    def colour(p, c, b): white = (c.min(1) > .62) & (p[:, 1] < 1.0); return np.where(white[:, None], np.array((.24, .18, .32)), tone(c, 1.12, 1.25))
    sword = tripo.tool('Katana', rig, 900, 2.35, (.9, .6 - .58, 0), .80, turn=((1, 0, 0), (0, -1, 0), (0, 0, -1)), colour=lambda p, c: tone(c, 1.05, 1.1))
    under = Mesh(); tripo.legs(under, srgb('3a2a44'), .60, .11)
    return [under.build('Legs', rig), tripo.soldier('General', rig, who, pose, 9000, 2.3, 1.90, colour, 1.62), sword]


def tengu(rig):
    f, pose = turned(-27), {}
    pose.update(Hips=((.14, .80, -.035), (.13, .92, -.04), f), Chest=((.12, 1.02, -.05), (.14, 1.28, -.07), f), Head=((.14, 1.34, -.05), (.14, 1.55, -.05), turned(-77)))
    legs = dict(Left=((.05, .78, -.10), (.04, .45, -.13), (-.03, .10, -.165), -90), Right=((.22, .78, .03), (.31, .45, .07), (.46, .10, .07), 24))
    for s, (h, k, a, d) in legs.items(): pose.update({s + 'UpperLeg': (h, k), s + 'LowerLeg': (k, a), s + 'Foot': (a, (a[0] + .14 * math.sin(math.radians(d)), .03, a[2] + .14 * math.cos(math.radians(d))))})
    def who(p):
        x, y, z = p.T; r = [('Chest', y > .95), ('Head', (y > 1.355) | ((y > 1.31) & (np.hypot(x - .14, z + .05) < .125)))]
        low = y < 1.09; r += arm(p, (((x > .31) | ((x > .185) & (z > .118))) & low | ((x > .28 - .35 * z) & (z > -.10) | (z > .2)) & ~low) & (y > .84) & (y < 1.345), 'Right', [(.33, 1.26, .0), (.47, 1.16, .12), (.21, 1.25, .30), (.10, 1.26, .33)], pose, y < 1.12)
        r += arm(p, (x < -.075 - (z + .1) * .55) & (y > .76) & (y < 1.33), 'Left', [(-.03, 1.22, -.17), (-.30, 1.21, -.10), (-.50, 1.22, .02), (-.63, 1.24, .07)], pose, y < 1.12)
        for s, (h, k, a, _) in legs.items():
            c = np.array((-.04, -.09) if s == 'Left' else (.27, .12)); r += [(s + 'UpperLeg', (np.hypot(x - c[0], z - c[1]) < .19) & (y < .46)), (s + 'LowerLeg', (along(p, k, a)[1] < .07) & (y < .36)), (s + 'Foot', (y < .125) & ((x < .2) == (s == 'Left')))]
        return pick(rig, p, r)
    m = Mesh(); gold, dark, bone = srgb('d9a53a'), srgb('262230'), srgb('e8dcc4'); pts = [(-.66, -.16), (-.60, -.20), (-.46, .02), (-.2, .10), (0, .07), (.2, .10), (.46, .02), (.60, -.20), (.66, -.16)]
    m.tube([((.9 + a, .6 + b, 0), r, r, 'Weapon') for (a, b), r in zip(pts, (.006, .014, .020, .022, .024, .022, .020, .014, .006))], dark, sides=6)
    for a, b in ((-.46, .02), (-.2, .10), (.2, .10), (.46, .02)): m.tube([((.9 + a - .03, .6 + b - .012 * (1 if a < 0 else -1), 0), .028, .028, 'Weapon'), ((.9 + a + .03, .6 + b + .012 * (1 if a < 0 else -1), 0), .028, .028, 'Weapon')], gold, sides=6)
    m.tube([((.9 - .60, .6 - .19, 0), .004, .004, 'Weapon'), ((.9 + .60, .6 - .19, 0), .004, .004, 'Weapon')], bone, sides=3)
    w = tripo.load('CrowWing', 1.0); tripo.weld(w); tripo.paint_on(w, tripo.sample(w.data, tripo.picture(w))); tripo.reduce(w, 1500); p = tripo.points(w.data); tripo.drop(w, abs(p[:, 0]) < .15)      # a whole crow came out, we only want its wings
    p = tripo.points(w.data); side = np.sign(p[:, 0]); root = p[abs(p[:, 0]) < .22].mean(0); tripo.put(w.data, np.stack((p[:, 0] * .95 - side * .10, 1.20 + (p[:, 1] - root[1]) * .80, -.17 + (p[:, 2] - root[2]) * .6), 1)); w.data.update()
    c = tone(np.stack([tripo.marked(w, 'c%d' % k) for k in range(3)], 1), 1.5, 1.2, (.95, .95, 1.15)); [w.data.attributes.remove(w.data.attributes[n]) for n in ('c0', 'c1', 'c2')]; w.data.uv_layers.remove(w.data.uv_layers[0]); tripo.ink(w, c, .8); tripo.calm(w, 1); tripo.bind(w, rig, {'Chest': np.ones(len(w.data.vertices))}); tripo.legs(m, srgb('2b2630'), .6)
    return [tripo.soldier('Crow', rig, who, pose, 2600, 1.8, 1.92, lambda p, c, b: tone(c, 1.15, 1.2), 1.14, lambda p: (p[:, 2] > .27) & ((p[:, 1] > 1.305) | ((p[:, 0] < .07) & (p[:, 1] > 1.2)))), m.build('Bow', rig), w]


def umbrella(rig):
    """A haunted umbrella: hangs in the air on nothing, looks with one eye and dives with its tip."""
    u = tripo.load('Umbrella', 1.0); tripo.weld(u); tripo.paint_on(u, tripo.sample(u.data, tripo.picture(u))); tripo.reduce(u, 150000); p = tripo.points(u.data)
    tripo.reduce(u, 3000, ((abs(p[:, 0]) < .24) & (p[:, 1] > .48) & (p[:, 1] < .76) & (p[:, 2] > -.05)) * .7)
    p = tripo.points(u.data); c = tone(np.stack([tripo.marked(u, 'c%d' % k) for k in range(3)], 1), 1.15, 1.1); eye = (abs(p[:, 0]) < .22) & (p[:, 1] > .50) & (p[:, 1] < .74) & (c[:, 0] - c[:, 2] > .25) & (c[:, 1] > c[:, 0] * .5); c[eye] = tone(c[eye], 1.7, 1.15); [u.data.attributes.remove(u.data.attributes[n]) for n in ('c0', 'c1', 'c2')]; u.data.uv_layers.remove(u.data.uv_layers[0])
    tail = tripo.smooth(.42, .30, p[:, 1]); tripo.put(u.data, p * 1.0 + np.array((0, .58, 0))); u.data.update(); tripo.ink(u, c, .8); tripo.calm(u, 1); tripo.bind(u, rig, {'Hips': (tail > .5) * 1.0, 'Chest': (tail <= .5) * 1.0}); return [u]


MODELS = dict(Parasol=umbrella, Ashigaru=ashigaru, Oni=oni, General=general, Tengu=tengu)
