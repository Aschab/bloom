"""An ink painting of one of our own models, for guardians that nobody has painted yet. A picture of the same name in Share/Art/Painting that was painted by hand is better: just replace the file.
`blender -b -P portrait.py -- General Idle 0 200 ../Share/Art/Painting/General.png` (model, clip, frame in it, side it is seen from, file)"""
import os, sys, math, json, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector

model, clip, frame, yaw, out = sys.argv[sys.argv.index('--') + 1:][:5]; frame, yaw = int(frame), float(yaw); SIZE = 1500; rng = np.random.default_rng(7)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f'../Assets/BloomGame/Art/Models/{model}.fbx')); sc = bpy.context.scene
clips = json.load(open(f'../Assets/BloomGame/Art/Models/{model}.clips.json')); sc.frame_set(next(c['start'] for c in clips['clips'] if c['name'] == clip) + frame)
dg = bpy.context.evaluated_depsgraph_get(); pts = [o.evaluated_get(dg).matrix_world @ Vector(c) for o in sc.objects if o.type == 'MESH' for c in o.evaluated_get(dg).bound_box]; lo = Vector(map(min, zip(*pts))); hi = Vector(map(max, zip(*pts))); mid = (lo + hi) / 2; tall = max((hi - lo).length * .5, .1)
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera = cam; a = math.radians(yaw); d = Vector((math.sin(a), math.cos(a), -.04)).normalized(); cam.location = mid - d * tall * 4.6; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 72
sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'VERTEX'; sh.show_object_outline = False; sh.show_cavity = True; sh.show_shadows = True; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = SIZE; sc.render.image_settings.color_mode = 'RGBA'
tmp = tempfile.mktemp('.png'); sc.render.filepath = tmp; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(tmp); px = np.array(im.pixels[:], np.float32).reshape(SIZE, SIZE, 4); rgb, alpha = px[..., :3], px[..., 3]


def noise(n, stretch=(1, 1)):
    h, w = max(2, int(n * stretch[0])), max(2, int(n * stretch[1])); g = rng.random((h + 1, w + 1)); y, x = np.mgrid[0:SIZE, 0:SIZE] / SIZE; y, x = y * h, x * w; j, i = y.astype(int), x.astype(int); v, u = y - j, x - i; v, u = v * v * (3 - 2 * v), u * u * (3 - 2 * u)
    return (g[j, i] * (1 - u) + g[j, i + 1] * u) * (1 - v) + (g[j + 1, i] * (1 - u) + g[j + 1, i + 1] * u) * v


def shift(a, dx, dy): return np.roll(np.roll(a, dy, 0), dx, 1)
def soft(a, n):
    for _ in range(n): a = (a * 2 + shift(a, 1, 0) + shift(a, -1, 0) + shift(a, 0, 1) + shift(a, 0, -1)) / 6
    return a
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


wob, hair = noise(60) - .5, noise(30, (1, 12)); jy, jx = np.mgrid[0:SIZE, 0:SIZE]; jx = np.clip(jx + wob * 9, 0, SIZE - 1).astype(int); jy = np.clip(jy + (noise(60) - .5) * 9, 0, SIZE - 1).astype(int); rgb, alpha = rgb[jy, jx], alpha[jy, jx]      # an unsteady hand
hi, lo = rgb.max(-1), rgb.min(-1); chroma = np.clip((hi - lo) * 2.6 - .35, 0, 1) * step(.12, .3, hi); lum = rgb @ np.array([.3, .55, .15]); s = lum / max(np.percentile(lum[alpha > .5], 97), .05); red = chroma * (rgb[..., 0] > rgb[..., 2] * 1.5)
wash = 1 - .30 * step(.86, .70, s + (noise(9) - .5) * .25) - .32 * step(.55, .40, s + (noise(14) - .5) * .25) - .36 * step(.28, .16, s + (hair - .5) * .20); wash = np.clip(wash + .16 * step(.62, .9, hair) * step(.3, .12, s), .03, 1)      # three washes, bristles in the darkest
edge = np.zeros_like(alpha)
for q in (alpha, soft(s * alpha, 2)): edge = np.maximum(edge, step(.10, .34, np.hypot(shift(q, 2, 0) - shift(q, -2, 0), shift(q, 0, 2) - shift(q, 0, -2)) * (.55 + .9 * noise(18))))
edge = step(.18, .55, soft(edge, 3) * 1.25); tone = wash * (1 - .93 * edge); body = np.repeat(tone[..., None], 3, 2) * np.array([1, .985, .96]); body = np.where((red > .25)[..., None], np.array([.74, .13, .10]) * (.45 + .75 * tone[..., None]), body); a = np.clip(np.maximum(alpha, edge), 0, 1)[..., None]
for _ in range(70):      # drops thrown off the brush
    k = rng.integers(0, len(np.nonzero(edge > .6)[0])); y0, x0 = (q[k] for q in np.nonzero(edge > .6)); r = abs(rng.normal(0, 4)) + 1.2; x0 += rng.normal(0, 60); y0 += rng.normal(0, 60); x1, x2, y1, y2 = (int(np.clip(v, 0, SIZE)) for v in (x0 - r - 2, x0 + r + 2, y0 - r - 2, y0 + r + 2))
    if x2 > x1 and y2 > y1: gy, gx = np.mgrid[y1:y2, x1:x2]; m = np.clip(r - np.hypot(gx - x0, gy - y0), 0, 1)[..., None]; body[y1:y2, x1:x2] = body[y1:y2, x1:x2] * (1 - m) + .08 * m; a[y1:y2, x1:x2] = np.maximum(a[y1:y2, x1:x2], m)
final = np.ones((SIZE, SIZE, 4), np.float32); final[..., :3] = 1 * (1 - a) + np.clip(body, 0, 1) * a; ys, xs = np.nonzero(a[..., 0] > .1); pad = 24; final = final[max(0, ys.min() - pad):ys.max() + pad, max(0, xs.min() - pad):xs.max() + pad]
img = bpy.data.images.new('Ink', final.shape[1], final.shape[0]); img.pixels = final.ravel(); img.filepath_raw = os.path.abspath(out); img.file_format = 'PNG'; img.save(); print('PORTRAIT', img.filepath_raw, final.shape)
