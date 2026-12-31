"""The painted pieces of the interface. White ones carry only a shape, so that the game can tint them; the others bring their own colours.
Run: Blender --background --python textures.py. Pixels are drawn twice as large and averaged, so edges stay clean."""
import bpy, os, math, numpy as np
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/BloomGame/Art/UI'); os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(4); INK = np.array((.105, .085, .110)); PAPER = np.array((.965, .915, .820)); GOLD = np.array((.86, .62, .20)); RED = np.array((.70, .10, .09))


def noise(h, w, fy, fx):
    fy, fx = max(1, int(fy)), max(1, int(fx)); g = rng.random((fy + 2, fx + 2)); y = np.linspace(0, fy, h, endpoint=False); x = np.linspace(0, fx, w, endpoint=False)
    iy, ix = y.astype(int), x.astype(int); ty, tx = (y - iy), (x - ix); ty, tx = ty * ty * (3 - 2 * ty), tx * tx * (3 - 2 * tx)
    a = g[iy][:, ix] * (1 - tx) + g[iy][:, ix + 1] * tx; b = g[iy + 1][:, ix] * (1 - tx) + g[iy + 1][:, ix + 1] * tx
    return a * (1 - ty)[:, None] + b * ty[:, None]


def around(a, r, k, seed, bands=1):
    """Noise that closes in a circle: k cells round, bands from the middle out."""
    g = np.random.default_rng(seed).random((bands + 2, k)); u = (a / (2 * np.pi) % 1) * k; i = u.astype(int) % k; t = u - np.floor(u); t = t * t * (3 - 2 * t)
    v = np.clip(r, 0, 1) * bands; j = v.astype(int); s = v - j; s = s * s * (3 - 2 * s)
    return (g[j, i] * (1 - t) + g[j, (i + 1) % k] * t) * (1 - s) + (g[j + 1, i] * (1 - t) + g[j + 1, (i + 1) % k] * t) * s


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def grid(h, w): y, x = np.mgrid[0:h, 0:w]; return (y + .5), (x + .5)
def mix(a, b, t): return a + (b - a) * t[..., None]


def save(name, a, rgb=None):
    """a: how opaque, rgb: colours or None for white. Halves the picture."""
    h, w = a.shape; a = np.clip(a, 0, 1); c = np.ones((h, w, 3)) if rgb is None else np.clip(np.broadcast_to(rgb, (h, w, 3)), 0, 1)
    p = c * a[..., None]; q = lambda m: (m[0::2, 0::2] + m[1::2, 0::2] + m[0::2, 1::2] + m[1::2, 1::2]) / 4; a, p = q(a), q(p); c = np.where(a[..., None] > .002, p / np.maximum(a, .002)[..., None], 1)
    h, w = a.shape; px = np.concatenate([c, a[..., None]], -1).astype(np.float32); im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'STRAIGHT'; im.pixels.foreach_set(px[::-1].ravel()); im.filepath_raw = f'{OUT}/{name}.png'; im.file_format = 'PNG'; im.save(); print(name, w, h)


def polar(n): y, x = grid(n, n); x, y = x / n * 2 - 1, 1 - y / n * 2; return np.hypot(x, y), np.arctan2(y, x), x, y


# ------------------------------------------------------------ brush shapes, tinted by the game
r, a, _, _ = polar(512); wob = (around(a, r, 9, 1) - .5) * .06 + (around(a, r, 34, 2) - .5) * .05 + (around(a, r, 90, 3) - .5) * .03
save('Blob', smooth(.02, -.02, r - .90 - wob) * (.90 + .10 * noise(512, 512, 60, 60)))

r, a, _, _ = polar(512); br = noise(512, 512, 80, 80); save('Ring', smooth(.02, -.02, abs(r - .86 - wob * .6) - .055 - .03 * np.sin(a + 1)) * (.55 + .45 * smooth(.2, .5, br)))

# A stroke: full of ink where it starts, bristles where it ends.
h, w = 256, 2048; y, x = grid(h, w); u, v = x / w, y / h * 2 - 1; hairs = noise(h, w, 62, 5) * .62 + noise(h, w, 118, 14) * .38; edge = .62 + .22 * (noise(h, w, 1, 34) - .5) + .20 * (noise(h, w, 1, 150) - .5); body = smooth(.05, -.05, abs(v) - edge)
wisps = smooth(.05, -.05, abs(v + .05) - (.94 - .30 * u)) * smooth(.60, .72, hairs) * smooth(.02, .10, u); dry = .10 + 1.05 * smooth(.45, 1.02, u) ** 1.5; start = smooth(.0, .016, u - .012 * hairs - .010 * (abs(v) ** 2))
save('Stroke', np.maximum(body, wisps * .85) * start * smooth(dry - .10, dry + .06, hairs + .12 * (1 - abs(v))) * smooth(1.0, .985, u + .02 * hairs))

# The same, full to both ends: the shader decides where it stops.
hairs = noise(h, w, 46, 7) * .7 + noise(h, w, 110, 20) * .3; edge = .72 + .20 * (noise(h, w, 1, 40) - .5) + .16 * (noise(h, w, 1, 170) - .5); save('Bar', smooth(.05, -.05, abs(v) - edge) * (.80 + .20 * smooth(.2, .6, hairs)) * smooth(0, .012, u - .008 * hairs) * smooth(1, .990, u + .006 * hairs))

# A pointed line, thin at both ends.
h, w = 64, 2048; y, x = grid(h, w); u, v = x / w, y / h * 2 - 1; high = .92 * np.sin(np.pi * np.clip(u, 0, 1)) ** .55; save('Line', smooth(.10, -.10, abs(v) - high * (.86 + .28 * (noise(h, w, 1, 90) - .5))) * (.86 + .14 * noise(h, w, 9, 30)))

# A round pot of ink, brushed twice round, its rim torn into bristles.
r, a, _, _ = polar(768); t = (a / (2 * np.pi)) % 1; hair = around(a + r * 1.3, r, 150, 7, 9) * .6 + around(a, r * 1.02, 26, 8, 26) * .4; rim = .80 + .05 * around(a, r, 7, 9); solid = smooth(.02, -.02, r - rim + (hair - .5) * .06)
torn = smooth(.02, -.02, r - (rim + .16 * around(a, r, 11, 10) + .02)) * smooth(.50, .66, hair + .22 * smooth(.95, .80, r)); save('Orb', np.maximum(solid, torn))

# Wet paint turning in a bowl: the colour comes from the game, light and shade from here.
r, a, _, _ = polar(512); turn = a + 3.2 * r; streaks = around(turn, r, 9, 11, 3) * .55 + around(turn * 1.0, r, 26, 12, 7) * .30 + around(turn, r, 60, 13, 16) * .15; lum = .70 + .42 * smooth(.25, .75, streaks); lum = lum * (1 - .30 * smooth(.70, .98, r)) + .30 * smooth(.72, .86, streaks) * smooth(.95, .5, r)
save('Swirl', smooth(.015, -.015, r - .93 - (around(a, r, 13, 14) - .5) * .05), np.repeat(np.clip(lum, 0, 1.0)[..., None], 3, -1))

# A brushed diamond for each white charge.
h = w = 256; y, x = grid(h, w); d = abs(x / w * 2 - 1) + abs(y / h * 2 - 1); save('Diamond', smooth(.02, -.02, d - .86 - .07 * (noise(h, w, 14, 14) - .5)))

# A stamp with worn edges.
h, w = 256, 512; y, x = grid(h, w); X, Y = abs(x - w / 2), abs(y - h / 2); q = np.hypot(np.maximum(X - (w / 2 - 44), 0), np.maximum(Y - (h / 2 - 44), 0)) - 30; worn = noise(h, w, 40, 80) * .6 + noise(h, w, 90, 180) * .4
save('Seal', smooth(2.5, -2.5, q + 9 * (noise(h, w, 18, 36) - .5)) * (1 - .55 * smooth(.70, .84, worn)))

# ------------------------------------------------------------ things that bring their own colours
def petal(x, y, k):
    t = k * 2 * np.pi / 5 + np.pi / 2; cx, cy = np.cos(t), np.sin(t); u, v = x * cx + y * cy, -x * cy + y * cx; round_ = np.hypot((u - .50) / .37, v / (.34 * (1 - .10 * u))) - 1; return np.maximum(round_, .05 - .9 * np.hypot((u - .93) / .8, v))


def blossom(name, fill, line, n=512):
    r, a, x, y = polar(n); d = np.min([petal(x, y, k) for k in range(5)], 0); d = np.minimum(d, (r - .22) * 2); alpha = smooth(.03, -.03, d - .07); c = mix(np.broadcast_to(line, (n, n, 3)), fill, smooth(.0, -.09, d)); seams = np.zeros((n, n))
    for k in range(5):
        t = k * 2 * np.pi / 5 + np.pi / 2 + np.pi / 5; u, v = x * np.cos(t) + y * np.sin(t), -x * np.sin(t) + y * np.cos(t); seams = np.maximum(seams, smooth(.022, .008, abs(v)) * smooth(.12, .18, u) * smooth(.50, .40, u))
        for s in (-.32, 0, .32): t2 = k * 2 * np.pi / 5 + np.pi / 2 + s; e = .40 if s else .48; u, v = x * np.cos(t2) + y * np.sin(t2), -x * np.sin(t2) + y * np.cos(t2); seams = np.maximum(seams, smooth(.016, .005, abs(v)) * smooth(.06, .10, u) * smooth(e, e - .03, u)); seams = np.maximum(seams, smooth(.040, .026, np.hypot(u - e, v)))
    save(name, alpha, mix(c, line, np.maximum(seams, smooth(.10, .08, r))))


blossom('Blossom', np.array((.99, .97, .93)), INK); blossom('BlossomGold', GOLD * 1.12, np.array((.42, .25, .05)))


def box(h, w, pad, rad): y, x = grid(h, w); X, Y = abs(x - w / 2), abs(y - h / 2); q = np.hypot(np.maximum(X - (w / 2 - pad - rad), 0), np.maximum(Y - (h / 2 - pad - rad), 0)) - rad; return np.where((X < w / 2 - pad - rad) | (Y < h / 2 - pad - rad), np.maximum(X - (w / 2 - pad), Y - (h / 2 - pad)), q)


# The label of a button. Corners of 24 pixels stay as they are when it is stretched.
h, w = 128, 192; d = box(h, w, 8, 24) + 2.4 * (noise(h, w, 9, 13) - .5); save('Plate', smooth(1.2, -1.2, d), mix(np.broadcast_to(INK, (h, w, 3)), PAPER, smooth(-7, -9.5, d)))

# The sheet of a hanging scroll: a mount of plain silk round a paper field, corners of 32.
h = w = 512; d = box(h, w, 4, 6); fibre = noise(h, w, 128, 40) * .5 + noise(h, w, 40, 128) * .5; weave = .5 + .5 * np.sin(grid(h, w)[0] * np.pi / 2) * np.sin(grid(h, w)[1] * np.pi / 2); c = PAPER * (.955 + .06 * fibre + .012 * weave)[..., None]; c = mix(c, np.array((.80, .70, .54)), .55 * smooth(-26, 0, d)); c = mix(c, np.array((.60, .48, .32)), smooth(-3.6, -1.2, d) * .8); save('Sheet', smooth(1, -1, d), c)

# Plain paper for large grounds, repeating.
n = 1024
def tile(f): g = rng.random((f, f)); u = np.linspace(0, f, n, endpoint=False); i = u.astype(int); t = u - i; t = t * t * (3 - 2 * t); a = g[i][:, i] * (1 - t) + g[i][:, (i + 1) % f] * t; b = g[(i + 1) % f][:, i] * (1 - t) + g[(i + 1) % f][:, (i + 1) % f] * t; return a * (1 - t)[:, None] + b * t[:, None]
cloud = tile(5) * .5 + tile(13) * .3 + tile(41) * .2; grain = tile(256) * .5 + tile(128) * .5; save('Ground', np.ones((n, n)), PAPER * (.93 + .06 * cloud + .035 * grain)[..., None])

# A wooden rod with golden caps. The caps are 40 pixels wide on each side, the wood between them stretches.
h, w = 112, 1024; y, x = grid(h, w); X = abs(x - w / 2); v = (y - h / 2) / (h / 2); high = np.where(X > w / 2 - 74, .92, .66) - .10 * smooth(w / 2 - 22, w / 2 - 6, X) - np.where((X > w / 2 - 66) & (X < w / 2 - 52), .10, 0); d = np.maximum((abs(v) - high) * h / 2, X - (w / 2 - 5)); round_ = np.sqrt(np.clip(1 - (v / high) ** 2, 0, 1)); light = .42 + .75 * round_ * smooth(.9, -.7, v / high)
wood = np.array((.36, .20, .13)) * (.80 + .45 * (noise(h, w, 14, 9) * .6 + noise(h, w, 34, 26) * .4))[..., None]; gold = mix(np.broadcast_to(GOLD, (h, w, 3)), np.array((1, .90, .58)), smooth(.75, 1.02, light)); c = np.where((X > w / 2 - 74)[..., None], gold, wood) * light[..., None]; line = np.maximum(smooth(-5.5, -3.5, d), smooth(3.4, 1.6, abs(X - (w / 2 - 74)))); save('Roller', smooth(1, -1, d), mix(c, INK, line))

# A red cord with a knot.
h, w = 384, 96; y, x = grid(h, w); X, Y = x - w / 2, y; twist = .5 + .5 * np.sin((Y + X * 1.3) * .33); parts = [abs(X) - 7]; k = 236
for (cx, cy, rx, ry, t) in ((0, 0, 17, 15, 0), (-17, 5, 15, 10, .5), (17, 5, 15, 10, -.5), (-8, 26, 8, 20, .25), (8, 26, 8, 20, -.25), (0, -13, 12, 9, 0)): c_, s_ = math.cos(t), math.sin(t); u, vv = (X - cx) * c_ + (Y - k - cy) * s_, -(X - cx) * s_ + (Y - k - cy) * c_; parts.append((np.hypot(u / rx, vv / ry) - 1) * min(rx, ry))
d = np.min([np.maximum(parts[0], Y - 372)] + parts[1:], 0); inner = np.max([-abs(p) for p in parts[1:]], 0); c = np.array((.78, .13, .11)) * (.72 + .42 * twist)[..., None]; save('Cord', smooth(1, -1, d), mix(c, np.array((.24, .03, .04)), np.maximum(smooth(-4.5, -2.5, d), smooth(-2.2, -.8, inner) * .8)))

# A frame of gold with curls in its corners, corners of 96.
n = 640; y, x = grid(n, n); X, Y = n / 2 - abs(x - n / 2), n / 2 - abs(y - n / 2); d = np.minimum(X, Y); lines = np.maximum(smooth(2, 0, abs(d - 9) - 5), smooth(1.6, 0, abs(d - 25) - 1.6)); curl = np.zeros((n, n)); u, v = np.minimum(X, Y), np.maximum(X, Y)
def spiral(cx, cy, r0, r1, a0, turns, wide):
    m = np.full((n, n), 1e9)
    for q in np.linspace(0, 1, 90): t = a0 + turns * 2 * np.pi * q; rr = r0 + (r1 - r0) * q; m = np.minimum(m, np.hypot(X - cx - rr * math.cos(t), Y - cy - rr * math.sin(t)) - wide * (1.15 - .6 * q))
    return m
for (cx, cy, r0, r1, a0, tn, wd) in ((62, 62, 26, 5, math.pi * 1.25, 1.35, 4.5), (108, 47, 17, 3, math.pi, 1.2, 3.4), (47, 108, 17, 3, math.pi * 1.5, -1.2, 3.4), (148, 39, 11, 2, math.pi, 1.1, 2.6), (39, 148, 11, 2, math.pi * 1.5, -1.1, 2.6)): curl = np.maximum(curl, smooth(1.4, -.6, spiral(cx, cy, r0, r1, a0, tn, wd)))
al = np.maximum(lines, curl); shade = .5 + .5 * np.sin((x + y) * .018) * np.cos((x - y) * .011); save('Gold', al, mix(np.broadcast_to(GOLD * .86, (n, n, 3)), np.array((1.0, .88, .50)), smooth(.35, .95, shade)))
print('TEXTURES')
