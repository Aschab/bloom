"""Ink shapes for the interface: blob, brushed bar and ring, white with alpha so the game can tint them."""
import bpy, os, numpy as np
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/BloomGame/Art/UI'); os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(4)


def noise(h, w, fy, fx):
    g = rng.random((fy + 2, fx + 2)); y = np.linspace(0, fy, h, endpoint=False); x = np.linspace(0, fx, w, endpoint=False)
    iy, ix = y.astype(int), x.astype(int); ty, tx = (y - iy), (x - ix); ty, tx = ty * ty * (3 - 2 * ty), tx * tx * (3 - 2 * tx)
    a = g[iy][:, ix] * (1 - tx) + g[iy][:, ix + 1] * tx; b = g[iy + 1][:, ix] * (1 - tx) + g[iy + 1][:, ix + 1] * tx
    return a * (1 - ty)[:, None] + b * ty[:, None]


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def save(name, a):
    h, w = a.shape; px = np.ones((h, w, 4), np.float32); px[..., 3] = np.clip(a, 0, 1)
    im = bpy.data.images.new(name, w, h, alpha=True); im.alpha_mode = 'STRAIGHT'; im.pixels.foreach_set(px[::-1].ravel()); im.filepath_raw = f'{OUT}/{name}.png'; im.file_format = 'PNG'; im.save()


def polar(n):
    y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]; r, a = np.hypot(x, y), np.arctan2(y, x)
    w = sum(np.sin(a * k + rng.random() * 6.28) * amp for k, amp in ((3, .020), (5, .016), (9, .012), (17, .008), (31, .006)))
    return r, a, w


r, a, w = polar(256); save('Blob', smooth(.02, -.02, r - .90 - w) * (.90 + .10 * noise(256, 256, 40, 40)))
r, a, w = polar(256); br = noise(256, 256, 60, 60); save('Ring', smooth(.02, -.02, abs(r - .86 - w) - .055 - .03 * np.sin(a * 1.0 + 1)) * (.55 + .45 * smooth(.2, .5, br)))
h, wd = 96, 768; y, x = np.mgrid[-1:1:h * 1j, 0:1:wd * 1j]; edge = .66 + .16 * (noise(h, wd, 1, 60) - .5) + .10 * (noise(h, wd, 1, 180) - .5)
streak = noise(h, wd, 30, 10); tail = smooth(1.0, .80, x + .22 * streak); save('Bar', smooth(.05, -.05, abs(y) - edge) * smooth(0, .02, x - .012 * streak) * tail)
print('TEXTURES')
