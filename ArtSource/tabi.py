"""Tabi, the paper companion. Every form is cut into rigid paper facets that hinge on each other, so the game can fold it up edge by edge and unfold the next one.
Writes Tabi<Form>.fbx (facet number in the second texture coordinate), .jpg (paint) and .folds.json (the hinges)."""
import sys, os, math, json, heapq; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
import tripo, numpy as np
from mathutils import Matrix as M4
# faces, facets, height in metres, turn, how much a facet cares about lying flat
FORMS = dict(Crane=(900, 26, .72, 0, 1.0), Fox=(2600, 46, 1.05, 0, .5), Tree=(3000, 48, 1.25, 0, .4), Koi=(2200, 34, .62, 0, .5), Lantern=(2400, 40, .80, 0, .5), Butterfly=(1800, 30, .66, 0, 1.0), Lotus=(2600, 48, .50, 0, .7), Dragon=(3400, 48, 3.0, 0, .3))
SIZE = 1024


def load(name, height, turn):
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{ROOT}/Share/Models/New/Tabi/{name}/Tabi{name}.glb')
    ob = next(o for o in bpy.data.objects if o not in before and o.type == 'MESH'); ob.parent = None; me = ob.data; me.transform(M4.Rotation(math.radians(turn), 4, 'Z') @ ob.matrix_world); ob.matrix_world = M4()
    p = tripo.points(me); lo, hi = p.min(0), p.max(0); k = height / (hi[1] - lo[1]); mid = (lo + hi) / 2; tripo.put(me, (p - (mid[0], lo[1], mid[2])) * k); return ob


def arrays(me):
    me.calc_loop_triangles(); f = np.array([t.vertices[:] for t in me.loop_triangles]); p = tripo.points(me); a, b, c = p[f[:, 0]], p[f[:, 1]], p[f[:, 2]]; n = np.cross(b - a, c - a); area = np.linalg.norm(n, axis=1) / 2
    return p, f, (a + b + c) / 3, n / np.maximum(2 * area, 1e-12)[:, None], area


def neighbours(p, f):
    """Faces that share an edge by position, with that edge."""
    key = {}; ids = np.array([key.setdefault(tuple(v), len(key)) for v in np.round(p, 5)]); open_, near = {}, [[] for _ in f]
    for i, t in enumerate(ids[f]):
        for a, b in ((0, 1), (1, 2), (2, 0)):
            e = (min(t[a], t[b]), max(t[a], t[b]))
            for j in open_.get(e, ()): near[i].append((j, f[i][a], f[i][b])); near[j].append((i, f[i][a], f[i][b]))
            open_.setdefault(e, []).append(i)
    return near


def facets(c, n, area, near, count, flat):
    """Groups faces into flat neighbourhoods: seeds spread out, grow by cost, move to their middle, again."""
    size = np.ptp(c, axis=0).max(); rng = np.random.default_rng(5); seeds = [int(np.argmax(area))]; feat = np.hstack([c / size * 2.2, n * flat])
    while len(seeds) < count: d = np.min([((feat - feat[s]) ** 2).sum(1) for s in seeds], 0) * np.sqrt(area); seeds.append(int(np.argmax(d)))
    for turn in range(14):
        lab = np.full(len(c), -1); heap = [(0.0, s, k) for k, s in enumerate(seeds)]; mean = feat[seeds] if turn == 0 else mean
        while heap:
            d, i, k = heapq.heappop(heap)
            if lab[i] >= 0: continue
            lab[i] = k
            for j, _, _ in near[i]:
                if lab[j] < 0: heapq.heappush(heap, (d * .3 + float(((feat[j] - mean[k]) ** 2).sum()), j, k))
        lost = lab < 0
        if lost.any(): lab[lost] = np.argmin(((feat[lost][:, None] - mean[None]) ** 2).sum(2), 1)
        mean = np.array([np.average(feat[lab == k], axis=0, weights=area[lab == k] + 1e-9) if (lab == k).any() else feat[seeds[k]] for k in range(count)])
        seeds = [int(np.nonzero(lab == k)[0][np.argmin(((feat[lab == k] - mean[k]) ** 2).sum(1))]) if (lab == k).any() else seeds[k] for k in range(count)]
    return lab


def rot(axis, a):
    x, y, z = axis; c, s = math.cos(a), math.sin(a); k = 1 - c
    return np.array([[c + x * x * k, x * y * k - z * s, x * z * k + y * s], [y * x * k + z * s, c + y * y * k, y * z * k - x * s], [z * x * k - y * s, z * y * k + x * s, c + z * z * k]])


def hinges(p, f, c, n, area, near, lab, count, root_at):
    """A tree over the facets. Every facet turns about the edge it shares with its parent until it lies on top of it."""
    mid = np.array([np.average(c[lab == k], axis=0, weights=area[lab == k] + 1e-9) for k in range(count)]); nor = np.array([np.average(n[lab == k], axis=0, weights=area[lab == k] + 1e-9) for k in range(count)]); nor /= np.maximum(np.linalg.norm(nor, axis=1, keepdims=True), 1e-9)
    big = np.array([area[lab == k].sum() for k in range(count)]); shared = {}
    for i, lst in enumerate(near):
        for j, a, b in lst:
            if lab[i] < lab[j]: shared.setdefault((lab[i], lab[j]), []).extend((p[a], p[b]))
    reach = np.linalg.norm(mid - np.array(root_at), axis=1); root = int(np.argmin(reach / reach.max() - .6 * big / big.max())); parent = np.full(count, -1); depth = np.zeros(count, int); done = {root}; hinge = np.tile(mid[root], (count, 1)); axis = np.tile([1.0, 0, 0], (count, 1)); angle = np.zeros(count)
    while len(done) < count:
        best = None
        for (a, b), pts in shared.items():
            for u, v in ((a, b), (b, a)):
                if u in done and v not in done:
                    s = np.ptp(np.array(pts), axis=0); w = np.linalg.norm(s) / (1 + .35 * depth[u])
                    if best is None or w > best[0]: best = (w, u, v, np.array(pts))
        if best is None:      # an island: it hangs on the nearest facet
            todo = [k for k in range(count) if k not in done]; d = np.linalg.norm(mid[todo][:, None] - mid[sorted(done)][None], axis=2); i, j = np.unravel_index(np.argmin(d), d.shape); v, u = todo[i], sorted(done)[j]
            mine, his = p[f[lab == v].ravel()], c[lab == u]; near_ = mine[np.argmin(np.linalg.norm(mine - mid[u], axis=1))]; side = np.cross(nor[u], mid[v] - mid[u]); side /= max(np.linalg.norm(side), 1e-9); best = (0, u, v, np.array([near_ - side * .01, near_ + side * .01]))
        _, u, v, pts = best; h = pts.mean(0); _, _, vt = np.linalg.svd(pts - h); ax = vt[0]; parent[v] = u; depth[v] = depth[u] + 1; done.add(v); hinge[v] = h
        flat = lambda q: q - ax * (q @ ax)
        dc, dp = flat(mid[v] - h), flat(mid[u] - h); up = flat(nor[u]); dc, dp = dc / max(np.linalg.norm(dc), 1e-9), dp / max(np.linalg.norm(dp), 1e-9)
        a = math.atan2(np.cross(dc, dp) @ ax, dc @ dp); half = rot(ax, a / 2) @ dc      # over the outside, not through the body
        if half @ up < 0: a -= math.copysign(2 * math.pi, a)
        if abs(a) > math.radians(265): a -= math.copysign(2 * math.pi, a)
        axis[v] = ax; angle[v] = a
    return dict(root=root, parent=parent, depth=depth, hinge=hinge, axis=axis, angle=angle, mid=mid, nor=nor)


def sum_(at, p, own):
    q = np.empty_like(p)
    for i, (r, v) in enumerate(at): q[own == i] = p[own == i] @ r.T + v
    return q


def ease(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)


def folded(t, fold):
    """Where every facet is when the sheet is folded this far: outermost facets first. The game does the same in TabiView."""
    n = len(t['parent']); top = max(1, t['depth'].max()); at = [None] * n
    for k in np.argsort(t['depth']):
        if t['parent'][k] < 0: at[k] = (np.eye(3), np.zeros(3)); continue
        a = ease(fold * 2.1 - 1.1 * (1 - t['depth'][k] / top)) * t['angle'][k]; r = rot(t['axis'][k], a); h = t['hinge'][k]; pr, pt = at[t['parent'][k]]; at[k] = (pr @ r, pr @ (h - r @ h) + pt)
    return at


def pressed(t, fold, p, own):
    """The last quarter: whatever sticks out of the packet is pressed into one flat diamond, the same for every form."""
    at = folded(t, fold); q = np.empty_like(p); r = t['root']; n = t['nor'][r]; x = np.cross([0, 1.0, 0], n); x = x / max(np.linalg.norm(x), 1e-6) if np.linalg.norm(x) > .05 else np.array([1.0, 0, 0]); y = np.cross(n, x)
    for i, (a, v) in enumerate(at): q[own == i] = p[own == i] @ a.T + v
    s = ease((fold - .55) / .45); f = np.stack(((q - t['mid'][r]) @ x, (q - t['mid'][r]) @ y, (q - t['mid'][r]) @ n), 1); R = np.ptp(p, axis=0).max() * .17; d = abs(f[:, 0]) + abs(f[:, 1]); k = 1 + (np.minimum(1, R / np.maximum(d, 1e-6)) - 1) * s
    f[:, 0] *= k; f[:, 1] *= k; f[:, 2] *= 1 - .96 * s; return f


def straight(ob):
    """The dragon is modelled as a curl. The game bends him along his own path, so here he is pulled straight: tail behind, head in front."""
    me = ob.data; p = tripo.points(me); e = tripo.edges(me); w = np.linalg.norm(p[e[:, 0]] - p[e[:, 1]], axis=1); near = [[] for _ in p]
    for (a, b), d in zip(e, w): near[a].append((b, d)); near[b].append((a, d))
    start = int(np.argmin(p[:, 1])); far = np.full(len(p), np.inf); far[start] = 0; heap = [(0.0, start)]
    while heap:
        d, i = heapq.heappop(heap)
        if d > far[i]: continue
        for j, l in near[i]:
            if d + l < far[j]: far[j] = d + l; heapq.heappush(heap, (d + l, j))
    lost = ~np.isfinite(far)
    if lost.any(): from mathutils.kdtree import KDTree; ok = np.nonzero(~lost)[0]; t = KDTree(len(ok)); [t.insert(p[i], int(i)) for i in ok]; t.balance(); far[lost] = [far[t.find(q)[1]] for q in p[lost]]
    top = p[:, 1].max(); head = p[:, 1] > top * .80; neck = np.percentile(far[head], 6); bins = np.linspace(0, neck, 34); line = np.array([p[abs(far - b) < neck / 40].mean(0) for b in bins])
    for _ in range(4): line[1:-1] = (line[:-2] + 2 * line[1:-1] + line[2:]) / 4
    seg = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; tan = np.gradient(line, axis=0); tan /= np.linalg.norm(tan, axis=1, keepdims=True)
    up = np.zeros_like(tan); u = np.array([0, 0, -1.0])      # his back fin points away from the belly; carried along the body without twisting
    for k in range(len(tan)): u = u - tan[k] * (u @ tan[k]); u /= np.linalg.norm(u); up[k] = u
    side = np.cross(up, tan); out = np.empty_like(p); q = np.clip(np.searchsorted(bins, np.minimum(far, neck)) - 1, 0, len(bins) - 2)
    d = np.stack([((p - line[np.clip(q + o, 0, len(bins) - 1)]) ** 2).sum(1) for o in (-2, -1, 0, 1, 2)], 1); q = np.clip(q + np.argmin(d, 1) - 2, 0, len(bins) - 1); r = p - line[q]
    out[:, 0] = (r * side[q]).sum(1); out[:, 1] = (r * up[q]).sum(1); out[:, 2] = seg[q] + (r * tan[q]).sum(1)
    h = head & (far >= neck * .98)      # the head stays rigid and looks forward along the body
    if h.any(): r = p[h] - line[-1]; out[h] = np.stack((r[:, 0], r[:, 1], r[:, 2] + seg[-1]), 1)
    return out


def paper(name):
    faces, count, height, turn, flat = FORMS[name]; hi = load(name, height, turn); tripo.weld(hi); paint = tripo.picture(hi)
    if len(hi.data.polygons) > 260000: tripo.reduce(hi, 220000)
    lo = tripo.copy(hi, 'Tabi' + name); lo.data.uv_layers.remove(lo.data.uv_layers[0]) if lo.data.uv_layers else None; tripo.reduce(lo, faces)
    l = tripo.islands(lo.data); tripo.drop(lo, np.bincount(l)[l] < 6)
    line = straight(lo) if name == 'Dragon' else None; p, f, c, n, area = arrays(lo.data); near = neighbours(p, f); lab = facets(c, n, area, near, count, flat); used = np.unique(lab); lab = np.searchsorted(used, lab); count = len(used)
    # every facet becomes a sheet of its own: no vertex belongs to two
    key = {}; vi = np.empty(f.shape, int); src = []; own = []
    for i, t in enumerate(f):
        for j, v in enumerate(t):
            k = (int(v), int(lab[i]))
            if k not in key: key[k] = len(src); src.append(v); own.append(lab[i])
            vi[i, j] = key[k]
    me = bpy.data.meshes.new('Tabi' + name); q = p[src]; me.from_pydata([B(v) for v in q], [], vi.tolist()); ob = bpy.data.objects.new('Tabi' + name, me); bpy.context.scene.collection.objects.link(ob); bpy.data.objects.remove(lo)
    tripo.unwrap(ob, (0, 0, 1, 1), .006); img = bpy.data.images.new('Paint', SIZE, SIZE); img.generated_color = (.93, .87, .74, 1); tripo.glow(hi, paint); tripo.bake(hi, ob, img, height * .012)
    img.filepath_raw = f'{MODELS}/Tabi{name}.jpg'; img.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 92; img.save()
    if name == 'Dragon': tripo.put(me, line[src]); a, b, d = (line[f[:, k]] for k in range(3)); n = np.cross(b - a, d - a); area = np.linalg.norm(n, axis=1) / 2; n = n / np.maximum(2 * area, 1e-12)[:, None]; c = (a + b + d) / 3; hp, hf = line, f
    else: hp, hf = p, f
    size = np.ptp(hp, axis=0); t = hinges(hp, hf, c, n, area, near, lab, count, hp.min(0) + size * np.array([.5, .35, .5])); own = np.array(own)
    uv = me.uv_layers.new(name='Facet'); loops = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', loops); uv.data.foreach_set('uv', np.stack((own[loops] + .5, np.zeros(len(loops)) + .5), 1).astype('f4').ravel()); me.uv_layers.active_index = 0
    tripo.ink(ob); red = [bool(np.all(m > (.45, 0, 0)) and m[0] > 1.7 * m[1]) for m in colours(ob, img, own, count)]
    with open(f'{MODELS}/Tabi{name}.folds.json', 'w') as fh: json.dump(dict(root=t['root'], facets=[dict(parent=int(t['parent'][k]), depth=int(t['depth'][k]), hinge=xyz(t['hinge'][k]), axis=xyz(t['axis'][k]), angle=round(math.degrees(t['angle'][k]), 1), mid=xyz(t['mid'][k]), normal=xyz(t['nor'][k]), red=red[k]) for k in range(count)]), fh, indent=0)
    bpy.data.objects.remove(hi); print('TABI', name, len(f), 'faces', count, 'facets, deepest', t['depth'].max(), 'size', size.round(2)); return ob, own, t


def xyz(v): return dict(zip('xyz', (round(float(q), 4) for q in v)))
def colours(ob, img, own, count): c = tripo.sample(ob.data, img); return [c[own == k].mean(0) for k in range(count)]


def show(ob, own, t, path):
    """The form, its facets, and five steps of folding."""
    m = tripo.glow(ob, bpy.data.images['Paint']); p = tripo.points(ob.data); size = np.ptp(p, axis=0).max(); mid = (p.min(0) + p.max(0)) / 2; sc = bpy.context.scene; made = []; rng = np.random.default_rng(3)
    for k, fold in enumerate((0, .25, .5, .75, 1)):
        o = tripo.copy(ob, 'S%d' % k); q = pressed(t, fold, p, own) if fold > .55 else sum_(folded(t, fold), p, own) - mid; c, s = math.cos(.6), math.sin(.6)
        if fold <= .55: q = np.stack((q[:, 0] * c + q[:, 2] * s, q[:, 1], q[:, 2] * c - q[:, 0] * s), 1)
        tripo.put(o.data, q + [(-2 + k) * size * -.95, 0, 0]); made.append(o)
    ob.hide_render = True; preview(path, [None], target=(0, 0, 0), dist=size * 7.4, yaw=180, pitch=10, size=1500, cols=1, colour='TEXTURE')


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; name = a[0]; reset(); ob, own, t = paper(name)
    if len(a) > 1: show(ob, own, t, f'{a[1]}/tabi_{name}.png')
    ob.data.materials.clear(); ob.hide_render = False; [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o is not ob]; tripo.ink(ob); export('Tabi' + name, [ob])
