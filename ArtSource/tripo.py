"""Brings the models of Share/Models into the game: loads the untouched .glb, cuts, reduces, paints, and fits it to our skeleton.
Character space as in bloomrig: x right, y up, z forward."""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Matrix, Vector
from bloomrig import B, ROOT

SHARE = os.path.join(ROOT, 'Share/Models')


def load(name, height, turn=0.0, up=None):
    """Tripo models look along +X. Returns the welded mesh standing on the ground at this height, looking forward."""
    before = set(bpy.data.objects); path = f'{SHARE}/New/{name}/{name}.glb'; bpy.ops.import_scene.gltf(filepath=path if os.path.exists(path) else f'{SHARE}/{name}/{name}.glb')      # a newer delivery wins
    ob = next(o for o in bpy.data.objects if o not in before and o.type == 'MESH'); ob.parent = None; ob.name = ob.data.name = name + 'High'
    me = ob.data; me.transform(Matrix.Rotation(math.radians(turn - 90), 4, 'Z') @ ob.matrix_world); ob.matrix_world = Matrix()
    if up: me.transform(up)
    p = points(me); lo, hi = p.min(0), p.max(0); k = height / (hi[1] - lo[1]); mid = (lo + hi) / 2
    put(me, (p - (mid[0], lo[1], mid[2])) * k); return ob


def points(me):
    """Vertices in character space."""
    a = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('co', a); a = a.reshape(-1, 3); return np.stack((-a[:, 0], a[:, 2], -a[:, 1]), 1)


def put(me, p):
    a = np.stack((-p[:, 0], -p[:, 2], p[:, 1]), 1).astype('f4'); me.vertices.foreach_set('co', a.ravel()); me.update()


def only(ob):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob


def weld(ob, d=1e-5):
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=d); bm.to_mesh(ob.data); bm.free()


def drop(ob, bad):
    """Removes the vertices where bad is true."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v, x in zip(bm.verts, bad) if x], context='VERTS'); bm.to_mesh(ob.data); bm.free()


def islands(me):
    """The connected piece every vertex belongs to, 0 being the largest."""
    e = np.empty(len(me.edges) * 2, 'i4'); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); lab = np.arange(len(me.vertices))
    while True:
        m = np.minimum(lab[e[:, 0]], lab[e[:, 1]]); new = lab.copy(); np.minimum.at(new, e[:, 0], m); np.minimum.at(new, e[:, 1], m); new = new[new]
        if (new == lab).all(): break
        lab = new
    _, inv, n = np.unique(lab, return_inverse=True, return_counts=True); order = np.argsort(-n); rank = np.empty_like(order); rank[order] = np.arange(len(order)); return rank[inv]


def reduce(ob, faces, keep=None):
    """keep: 0..1 per vertex, where detail must survive."""
    only(ob); m = ob.modifiers.new('Reduce', 'DECIMATE'); m.ratio = faces / max(1, len(ob.data.polygons)); m.use_collapse_triangulate = True
    if keep is not None:
        g = ob.vertex_groups.new(name='Keep')
        for k in np.unique(keep): g.add(np.nonzero(keep == k)[0].tolist(), 1 - float(k), 'REPLACE')
        m.vertex_group = 'Keep'; m.vertex_group_factor = 1
    bpy.ops.object.modifier_apply(modifier=m.name); ob.vertex_groups.clear()


def mark(ob, name, value):
    """Keeps one number per vertex on the mesh, so that it survives cutting and reducing."""
    ob.data.attributes.new(name, 'FLOAT', 'POINT').data.foreach_set('value', np.asarray(value, 'f4'))


def marked(ob, name): a = np.empty(len(ob.data.vertices), 'f4'); ob.data.attributes[name].data.foreach_get('value', a); return a


def split(ob, side, where):
    """Cuts every face that joins the vertices where side is true to the others, if all its corners are in where."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if len({bool(side[v.index]) for v in f.verts}) > 1 and all(where[v.index] for v in f.verts)], context='FACES_ONLY'); bm.to_mesh(ob.data); bm.free()


def close(ob):
    """Fills the holes left by cutting."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.to_mesh(ob.data); bm.free()


def copy(ob, name):
    c = ob.copy(); c.data = ob.data.copy(); c.name = c.data.name = name; bpy.context.scene.collection.objects.link(c); return c


def calm(ob, rounds=3):
    """Softens the shading, so light falls in large shapes instead of on every wrinkle."""
    me = ob.data; n = np.empty(len(me.vertices) * 3, 'f4'); me.vertices.foreach_get('normal', n); n = n.reshape(-1, 3).astype(float); e = np.empty(len(me.edges) * 2, 'i4'); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    for _ in range(rounds):
        s = n.copy(); np.add.at(s, e[:, 0], n[e[:, 1]]); np.add.at(s, e[:, 1], n[e[:, 0]]); n = s / np.maximum(np.linalg.norm(s, axis=1, keepdims=True), 1e-6)
    me.normals_split_custom_set_from_vertices(n.tolist())


# ---------------------------------------------------------------- paint
def unwrap(ob, box, margin=.004):
    """Fresh, tidy texture coordinates inside box = (u0, v0, u1, v1)."""
    only(ob); me = ob.data
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=margin, area_weight=0, correct_aspect=True); bpy.ops.object.mode_set(mode='OBJECT')
    a = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers[0].data.foreach_get('uv', a); a = a.reshape(-1, 2); a = np.array(box[:2]) + a * (np.array(box[2:]) - np.array(box[:2])); me.uv_layers[0].data.foreach_set('uv', a.astype('f4').ravel())


def picture(ob):
    """The colour image of an untouched model."""
    for n in ob.data.materials[0].node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED': return n.inputs['Base Color'].links[0].from_node.image


def glow(ob, image=None, attribute=None):
    """A material that is nothing but its colour, so baking copies paint and no light."""
    m = bpy.data.materials.new('Glow'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); out = t.nodes.new('ShaderNodeOutputMaterial'); e = t.nodes.new('ShaderNodeEmission'); t.links.new(e.outputs[0], out.inputs[0])
    if image: n = t.nodes.new('ShaderNodeTexImage'); n.image = image; t.links.new(n.outputs[0], e.inputs[0])
    else: n = t.nodes.new('ShaderNodeVertexColor'); n.layer_name = attribute; t.links.new(n.outputs[0], e.inputs[0])
    ob.data.materials.clear(); ob.data.materials.append(m); return m


def bake(high, low, image, reach=.02):
    """Copies the paint of high onto the texture of low."""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.use_denoising = False
    m = bpy.data.materials.new('Target'); m.use_nodes = True; n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = image; m.node_tree.nodes.active = n; low.data.materials.clear(); low.data.materials.append(m)
    bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low
    bpy.ops.object.bake(type='EMIT', use_selected_to_active=True, cage_extrusion=reach, max_ray_distance=reach * 2, margin=6, use_clear=False)


def sample(me, image):
    """The colour of an untouched model at every vertex, sRGB 0..1."""
    w, h = image.size; px = np.empty(w * h * 4, 'f4'); image.pixels.foreach_get(px); px = px.reshape(h, w, 4); uv = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) % 1
    vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi); c = np.zeros((len(me.vertices), 3)); c[vi] = px[np.clip((uv[:, 1] * h).astype(int), 0, h - 1), np.clip((uv[:, 0] * w).astype(int), 0, w - 1), :3]; return c


# ---------------------------------------------------------------- fit to our skeleton
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def basis(d, n):
    d = d / np.linalg.norm(d); n = n - d * n.dot(d); n = n / np.linalg.norm(n); return np.stack((d, n, np.cross(d, n)), 1)


def pose_matrices(bones, pose):
    """How every bone travels from the rest pose of our skeleton to the pose the model was made in. pose: bone -> (head, tail, forward?) inside the model. A foot turned outwards stays flat on the ground."""
    out = {}
    for b, (_, h, t) in bones.items():
        h, t = np.array(h, float), np.array(t, float); ph, pt, *fwd = (np.array(x, float) for x in pose.get(b, (h, t))); d = (t - h) / np.linalg.norm(t - h); fwd = fwd or ([(pt - ph) * (1, 0, 1)] if b.endswith('Foot') else []); n = np.array((0, 0, 1.)) if abs(d[2]) < .9 else np.array((0, 1., 0))
        m = np.eye(4); m[:3, :3] = basis(pt - ph, fwd[0] if fwd else n) @ basis(d, n).T; m[:3, 3] = ph - m[:3, :3] @ h; out[b] = m
    return out


def straighten(p, w, bones, pose):
    """Undoes the pose of a model by turning the skinning round: posed the same way in the game, it has its own shape again. w: bone -> weight per point."""
    mats = pose_matrices(bones, pose); total = sum(w.values()); m = sum((k / total)[:, None, None] * mats[b][None] for b, k in w.items())
    return np.einsum('nij,nj->ni', np.linalg.inv(m), np.concatenate((p, np.ones((len(p), 1))), 1))[:, :3]


def chain(p, joints, width, first=None):
    """Weights along a limb. joints: points from the root to the tip, width: how soft each inner joint is. Returns one array per segment and the distance from the limb's axis."""
    best, at, seg = np.full(len(p), 1e9), np.zeros(len(p)), 0.0; stops = []
    for a, b in zip(joints, joints[1:]):
        a, b = np.array(a, float), np.array(b, float); l = np.linalg.norm(b - a); u = np.clip((p - a) @ (b - a) / l / l, 0, 1); d = np.linalg.norm(p - a - u[:, None] * (b - a), axis=1); m = d < best; best[m] = d[m]; at[m] = seg + u[m] * l; seg += l; stops.append(seg)
    steps = [np.ones(len(p))] + [smooth(s - w, s + w, at) for s, w in zip(stops[:-1], width)] + [np.zeros(len(p))]
    return [steps[k] - steps[k + 1] for k in range(len(joints) - 1)], best, at


def bind(ob, rig, w, single=False):
    if single: names = list(w); top = np.argmax(np.stack([w[n] for n in names]), 0); w = {n: (top == k) * 1.0 for k, n in enumerate(names)}
    ob.vertex_groups.clear()
    for b, k in w.items():
        g = ob.vertex_groups.new(name=b)
        for i in np.nonzero(k > .004)[0]: g.add([int(i)], float(k[i]), 'REPLACE')
    ob.parent = rig.ob; m = ob.modifiers.new('Rig', 'ARMATURE'); m.object = rig.ob


def ink(ob, rgb=(1, 1, 1), line=1.0):
    """Vertex colour, alpha is the outline width. rgb and line can be one value or one per vertex."""
    me = ob.data; c = np.ones((len(me.vertices), 4), 'f4'); c[:, :3] = rgb; c[:, 3] = line; vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi)
    while me.color_attributes: me.color_attributes.remove(me.color_attributes[0])
    a = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); a.data.foreach_set('color_srgb', c[vi].ravel()); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.materials.clear(); me.materials.append(bpy.data.materials.get('Ink') or bpy.data.materials.new('Ink'))


# ---------------------------------------------------------------- soldiers: one bone per vertex, colour in the vertices
JOINED = {frozenset(x) for x in (('Hips', 'Chest'), ('Hips', 'LeftUpperLeg'), ('Hips', 'RightUpperLeg'), *((s + a, s + b) for s in ('Left', 'Right') for a, b in (('UpperLeg', 'LowerLeg'), ('LowerLeg', 'Foot'), ('UpperArm', 'LowerArm'), ('LowerArm', 'Hand'))), ('Chest', 'LeftUpperArm'), ('Chest', 'RightUpperArm'))}


def edges(me): e = np.empty(len(me.edges) * 2, 'i4'); me.edges.foreach_get('vertices', e); return e.reshape(-1, 2)


def tone(c, gain=1.0, sat=1.0, tint=(1, 1, 1)):
    """Adjusts sRGB colours: brightness, how colourful, and a tint."""
    l = c @ np.array((.3, .55, .15)); return np.clip((l[:, None] + (c - l[:, None]) * sat) * gain * np.array(tint), 0, 1)


def paint_on(ob, c):
    for k in range(3): mark(ob, 'c%d' % k, c[:, k])


def part(ob, top, names, armpit):
    """Separates body parts that must not stretch into each other (a sleeve from the hip it touches) by doubling the vertices between them. top: bone per vertex. Returns the bone of every vertex of the new mesh."""
    me = ob.data; p = points(me); f = np.empty(len(me.polygons) * 3, 'i4'); me.polygons.foreach_get('vertices', f); f = f.reshape(-1, 3); b = top[f].copy()
    chest = names.index('Chest'); arms = [names.index(s + 'UpperArm') for s in ('Left', 'Right')]
    fine = np.array([[i == j or frozenset((x, y)) in JOINED for j, y in enumerate(names)] for i, x in enumerate(names)])
    low = fine.copy(); low[chest, arms] = low[arms, chest] = False; under = p[f][:, :, 1].mean(1) < armpit
    for k in np.nonzero((b != b[:, :1]).any(1))[0]:
        ok = low if under[k] else fine; t = b[k]
        if all(ok[x, y] for x in t for y in t): continue
        v, n = np.unique(t, return_counts=True); own = v[n.argmax()]; b[k] = [x if ok[own, x] and n.max() > 1 else own for x in t]
    key = f.astype('i8') * len(names) + b; u, first, inv = np.unique(key.ravel(), return_index=True, return_inverse=True); old = f.ravel()[first]
    new = bpy.data.meshes.new(me.name); new.from_pydata([me.vertices[i].co for i in old], [], inv.reshape(-1, 3).tolist()); new.update()
    for k in range(3): x = np.empty(len(me.vertices), 'f4'); me.attributes['c%d' % k].data.foreach_get('value', x); new.attributes.new('c%d' % k, 'FLOAT', 'POINT').data.foreach_set('value', x[old])
    ob.data = new; return b.ravel()[first]


def soldier(name, rig, who, pose, faces, measured, height, colour=lambda p, c, b: c, armpit=0.0, loose=None, soft=1):
    """An untouched model becomes a part of the crowd. who(p) names the bone of every point, pose says where our bones are inside the model; both in the units of a model `measured` tall.
    armpit: below this height sleeves come off the body. loose(p): what to throw away. Returns the reduced mesh, bound to the rig in its rest pose."""
    hi = load(name, measured); weld(hi); paint_on(hi, sample(hi.data, picture(hi)))
    if loose: drop(hi, loose(points(hi.data)))
    reduce(hi, 150000); lab = islands(hi.data); drop(hi, np.bincount(lab)[lab] < 200); names = list(rig.bones); idx = who(points(hi.data)); e = edges(hi.data)
    c = np.stack([marked(hi, 'c%d' % k) for k in range(3)], 1); d = np.zeros(len(c)); np.add.at(d, e.ravel(), 1); d = np.maximum(d, 1)[:, None]
    for _ in range(4):      # a point follows its neighbours, so that borders are clean; colours blend a little, because each vertex left over speaks for many
        votes = np.zeros((len(c), len(names)), 'f4'); np.add.at(votes, (e[:, 0], idx[e[:, 1]]), 1); np.add.at(votes, (e[:, 1], idx[e[:, 0]]), 1); votes[np.arange(len(c)), idx] += 1.5; idx = votes.argmax(1)
        s = np.zeros_like(c); np.add.at(s, e[:, 0], c[e[:, 1]]); np.add.at(s, e[:, 1], c[e[:, 0]]); c = c * .4 + s / d * .6
    paint_on(hi, c); used = np.unique(idx)
    for k in used: mark(hi, 'b%d' % k, idx == k)
    reduce(hi, faces); top = used[np.argmax(np.stack([marked(hi, 'b%d' % k) for k in used]), 0)]; top = part(hi, top, names, armpit); lab = islands(hi.data); keep = np.bincount(lab)[lab] >= max(9, faces // 200); drop(hi, ~keep); top = top[keep]
    p = points(hi.data); c = colour(p, np.stack([marked(hi, 'c%d' % k) for k in range(3)], 1), np.array(names)[top]); k = height / measured
    pose = {b: (np.array(v[0]) * k, np.array(v[1]) * k, *v[2:]) for b, v in pose.items()}; w = {names[j]: (top == j) * 1.0 for j in np.unique(top)}
    put(hi.data, straighten(p * k, w, rig.bones, pose)); hi.data.update()
    for a in ('c0', 'c1', 'c2'): hi.data.attributes.remove(hi.data.attributes[a])
    ink(hi, c, .8); calm(hi, soft); bind(hi, rig, w); return hi


def legs(m, rgb, fat=1.0, back=0.0):
    """Plain legs under a long robe, only seen when it lifts."""
    for s, x in (('Left', -1), ('Right', 1)):
        m.tube([((x * .09, .92, -back), .080 * fat, .080 * fat, s + 'UpperLeg'), ((x * .10, .68, -back * 1.3), .078 * fat, .078 * fat, s + 'UpperLeg'), ((x * .10, .47, -back * .3), .070 * fat, .070 * fat, s + 'UpperLeg')], rgb, sides=6); m.tube([((x * .10, .50, 0), .066 * fat, .066 * fat, s + 'LowerLeg'), ((x * .10, .08, 0), .045 * fat, .045 * fat, s + 'LowerLeg')], rgb, sides=6)


def tool(name, rig, faces, length, at, thin=1.0, bone='Weapon', turn=None, colour=lambda p, c: c, line=.8, whole=True):
    """A weapon: stands upright, `length` long, its lowest point `at` in character space, thickness scaled by thin. whole=False keeps only the largest piece."""
    hi = load(name, 1.0); weld(hi); drop(hi, (islands(hi.data) > 0) & (not whole)); paint_on(hi, sample(hi.data, picture(hi))); p = points(hi.data)
    if turn is not None: p = p @ np.array(turn, float).T; p -= (p.min(0) + p.max(0)) / 2; p[:, 1] -= p[:, 1].min(); p /= p[:, 1].max()
    put(hi.data, p * np.array((thin, 1, thin)) * length + np.array(at)); reduce(hi, faces); c = colour(points(hi.data), np.stack([marked(hi, 'c%d' % k) for k in range(3)], 1))
    while hi.data.uv_layers: hi.data.uv_layers.remove(hi.data.uv_layers[0])
    for a in ('c0', 'c1', 'c2'): hi.data.attributes.remove(hi.data.attributes[a])
    ink(hi, c, line); bind(hi, rig, {bone: np.ones(len(hi.data.vertices))}); return hi


def join(name, obs):
    only(obs[0])
    for o in obs[1:]: o.select_set(True)
    bpy.ops.object.join(); obs[0].name = obs[0].data.name = name; return obs[0]
