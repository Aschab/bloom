"""Brings animation from the owner's Synty packs onto our rig. First run in Blender: `blender -b -P mocap.py -- take` reads the packs once
and keeps what we use in ArtSource/Mocap/sumi.npz, so that later builds do not need the library.
A take is turned into the same bone matrices as Rig.solve, so both kinds of clip can be mixed on one timeline."""
import bpy, os, sys, math
import numpy as np
from mathutils import Matrix, Quaternion, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import B, F, U, PYR, ROOT, _frame, _twobone, grounded

LIB = '/Volumes/Arturonchis/superserious/PurePackages/Assets/Synty/'
FILE = os.path.join(ROOT, 'ArtSource/Mocap/sumi.npz')
BONES = dict(Hips='Hips', Spine='Spine_02', Chest='Spine_03', Neck='Neck', Head='Head',
    LeftUpperArm='Shoulder_L', LeftLowerArm='Elbow_L', LeftHand='Hand_L', RightUpperArm='Shoulder_R', RightLowerArm='Elbow_R', RightHand='Hand_R',
    LeftUpperLeg='UpperLeg_L', LeftLowerLeg='LowerLeg_L', LeftFoot='Ankle_L', RightUpperLeg='UpperLeg_R', RightLowerLeg='LowerLeg_R', RightFoot='Ankle_R')
NAMES = list(BONES); SWORD = 'AnimationSwordCombat/Animations/Polygon/'; MOVE = 'AnimationBaseLocomotion/Animations/Polygon/Feminine/'
A = SWORD + 'Attack/'
def _pair(d, n): return [f'{A}{d}/A_Attack_{n}_Sword.fbx', f'{A}{d}/A_Attack_{n}_ReturnToIdle_Sword.fbx']
TAKES = dict(
    HeavyA=_pair('HeavyCombo01', 'HeavyCombo01A'), HeavyB=_pair('HeavyCombo01', 'HeavyCombo01B'), HeavyC=_pair('HeavyCombo01', 'HeavyCombo01C'),
    LightA=_pair('LightCombo01', 'LightCombo01A'), LightB=_pair('LightCombo01', 'LightCombo01B'), LightC=_pair('LightCombo01', 'LightCombo01C'),
    Flourish=_pair('HeavyFlourish01', 'HeavyFlourish01'), Stab=_pair('HeavyStab01', 'HeavyStab01'), Fencing=_pair('LightFencing01', 'LightFencing01'), Leaping=_pair('LightLeaping01', 'LightLeaping01'),
    Pommel=[SWORD + 'Block/A_Parry_F_PommelStrike_Sword.fbx'], Shove=[SWORD + 'Block/A_Parry_F_CounterShove_Sword.fbx'], ParryL=[SWORD + 'Block/A_Parry_L_Sword.fbx'], ParryR=[SWORD + 'Block/A_Parry_R_Sword.fbx'],
    Twirl=[SWORD + 'Idle/Fidgets/A_Idle_Flourish01_Sword.fbx'], Energy=[SWORD + 'Idle/Fidgets/A_Idle_EnergeticStance01_Sword.fbx'], IdleSword=[SWORD + 'Idle/Base/A_Idle_Base_Sword.fbx'],
    HitF=[SWORD + 'Hit/HitReact/A_Hit_F_React_Sword.fbx'], HitHeavy=[SWORD + 'Hit/HitStagger/A_Hit_F_Stagger_Sword.fbx'], DeathF=[SWORD + 'Death/A_Death_F_01_Sword.fbx'], DodgeF=[SWORD + 'Dodge/A_Dodge_F_Sword.fbx'], RollF=[SWORD + 'Dodge/A_DodgeRoll_F_Sword.fbx'],
    Walk=[MOVE + 'Locomotion/Walk/A_Walk_F_Femn.fbx'], Run=[MOVE + 'Locomotion/Run/A_Run_F_Femn.fbx'], Sprint=[MOVE + 'Locomotion/Sprint/A_Sprint_F_Femn.fbx'], JumpRun=[MOVE + 'InAir/A_Jump_Running_Femn.fbx'], Fall=[MOVE + 'InAir/A_InAir_FallShort_Femn.fbx'], Land=[MOVE + 'InAir/A_Land_IdleSoft_Femn.fbx'])


def _open(path):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=LIB + path); return next(o for o in bpy.data.objects if o.type == 'ARMATURE')


def take():
    a = _open('AnimationSwordCombat/Samples/Meshes/PolygonSyntyCharacter.fbx'); w = a.matrix_world.to_3x3().normalized()
    rest = {n: (w @ a.data.bones[b].matrix_local.to_3x3()).normalized().inverted() for n, b in BONES.items()}; home = (a.matrix_world @ a.data.bones['Hips'].head_local).copy(); out = {}
    for name, files in TAKES.items():
        rot, hips, blade = [], [], []
        for f in files:
            a = _open(f); lo, hi = a.animation_data.action.frame_range; sc = bpy.context.scene
            for k in range(round(lo) + (1 if rot else 0), round(hi) + 1):
                sc.frame_set(k); m = {n: a.matrix_world @ a.pose.bones[b].matrix for n, b in BONES.items()}
                rot.append([list((m[n].to_3x3().normalized() @ rest[n]).to_quaternion()) for n in NAMES]); hips.append(list((m['Hips'].translation - home) / home.z))
                p = a.pose.bones.get('Prop_R'); blade.append(list((a.matrix_world @ p.matrix).to_3x3().col[1].normalized()) if p else (0, 0, 1))
        for k, v in (('rot', rot), ('hips', hips), ('blade', blade)): out[f'{name}.{k}'] = np.array(v, 'f4')
        print('TAKE', name, len(rot))
    os.makedirs(os.path.dirname(FILE), exist_ok=True); np.savez_compressed(FILE, **out)


# ---------------------------------------------------------------- playing a take on our rig
_data = None
def data():
    global _data
    if _data is None: _data = np.load(FILE)
    return _data
def length(name): return len(data()[name + '.rot']) - 1
def _swap(n): return n.replace('Left', '#').replace('Right', 'Left').replace('#', 'Right')


class Pose:
    """One moment of a take in world space: rotation from rest per bone, hips in units of hip height, brush direction."""
    def __init__(s, name, t, mirror=False):
        d = data(); r, h, b = d[name + '.rot'], d[name + '.hips'], d[name + '.blade']; t = max(0, min(len(r) - 1, t)); i = int(t); j = min(i + 1, len(r) - 1); u = t - i
        q = [Quaternion(r[i][k]).slerp(Quaternion(r[j][k]), u) for k in range(len(NAMES))]; s.rot = dict(zip(NAMES, (x.to_matrix() for x in q)))
        s.hips = Vector(h[i]).lerp(Vector(h[j]), u); s.blade = Vector(b[i]).slerp(Vector(b[j]), u, Vector(b[i])).normalized()
        if mirror:
            m = Matrix.Diagonal((-1, 1, 1)); s.rot = {_swap(n): m @ x @ m for n, x in s.rot.items()}; s.hips.x *= -1; s.blade.x *= -1
        s.hand = 'Left' if mirror else 'Right'


def solve(rig, pose, spin=0.0, lift=0.0, tilt=0.0, two=0.0, grip=.45, blade=None, hold=1.0, sink=0.0, long=1.16, butt=.58):
    """Bone matrices for a pose. two: how firmly the other hand holds the brush. blade: replaces the brush direction (vector in character space), hold blends back to the take's own."""
    s, h, t, out = rig.s, rig.h, rig.t, {}; root = PYR(tilt, spin); up = B((0, lift * s, 0)); high = h['Hips'].z
    def put(n, delta, pos): out[n] = Matrix.Translation(up + root @ pos) @ (root @ delta @ rig.rest[n].to_3x3()).to_4x4()
    d = pose.rot; at = {}; put('Root', Matrix.Identity(3), Vector()); at['Hips'] = h['Hips'] + pose.hips * high + Vector((0, 0, -sink * s))
    for n, p in (('Spine', 'Hips'), ('Chest', 'Spine'), ('Neck', 'Chest'), ('Head', 'Neck')): at[n] = at[p] + d[p] @ (h[n] - h[p])
    for n in ('Hips', 'Spine', 'Chest', 'Neck', 'Head'): put(n, d[n], at[n])
    for side in ('Left', 'Right'):
        ul, ll, fo = side + 'UpperLeg', side + 'LowerLeg', side + 'Foot'; a = at['Hips'] + d['Hips'] @ (h[ul] - h['Hips']); k = a + d[ul] @ (h[ll] - h[ul]); f = k + d[ll] @ (h[fo] - h[ll]); goal = grounded(d[fo], f, s); du, dl = d[ul], d[ll]
        if goal != f:      # the captured body had other legs and feet: bend the knee a little more
            mid, end, bend = _twobone(a, goal, (t[ul] - h[ul]).length, (t[ll] - h[ll]).length, d[ul] @ B((0, 0, 1))); du = _frame(mid - a, bend) @ _frame(t[ul] - h[ul], F).transposed(); dl = _frame(end - mid, bend) @ _frame(t[ll] - h[ll], F).transposed(); k, f = mid, end
        put(ul, du, a); put(ll, dl, k); put(fo, d[fo], f)
    arms = {}
    for side in ('Left', 'Right'):
        ua, la, ha = side + 'UpperArm', side + 'LowerArm', side + 'Hand'; a = at['Chest'] + d['Chest'] @ (h[ua] - h['Chest']); e = a + d[ua] @ (h[la] - h[ua]); w = e + d[la] @ (h[ha] - h[la]); arms[side] = (a, e, w)
        put(ua, d[ua], a); put(la, d[la], e); put(ha, d[ha], w)
    a, e, w = arms[pose.hand]; at_hand = w + (d[pose.hand + 'Hand'] @ (t[pose.hand + 'Hand'] - h[pose.hand + 'Hand'])) * .55
    way = pose.blade if blade is None else (B(blade).normalized() if hold >= 1 else pose.blade.lerp(B(blade).normalized(), hold).normalized())
    for reach in (long, -butt):      # neither end of the long brush may dig into the ground
        z = at_hand.z + lift * s + way.z * reach * s
        if z < .03 * s: want = max(-1, min(1, (.03 * s - at_hand.z - lift * s) / (reach * s))); flat = Vector((way.x, way.y, 0)); flat = flat.normalized() if flat.length > 1e-3 else Vector((0, -1, 0)); way = flat * math.sqrt(max(0, 1 - want * want)) + Vector((0, 0, want))
    put('Weapon', _frame(way, U if abs(way.dot(U)) < .95 else F) @ _frame(U, F).transposed(), at_hand)
    if two > 0:
        o = _swap(pose.hand + 'X')[:-1]; ua, la, ha = o + 'UpperArm', o + 'LowerArm', o + 'Hand'; a, e, w = arms[o]; goal = w.lerp(at_hand - way * grip * s, two); pole = (e - (a + w) / 2); pole = pole if pole.length > .02 else d['Chest'] @ Vector((0, .5, -1)); mid, end, bend = _twobone(a, goal, (t[ua] - h[ua]).length, (t[la] - h[la]).length, pole.normalized())
        r0 = B((0, 0, -1)); put(ua, _frame(mid - a, bend) @ _frame(t[ua] - h[ua], r0).transposed(), a); dl = _frame(end - mid, bend) @ _frame(t[la] - h[la], r0).transposed(); put(la, dl, mid); put(ha, dl, end)
    return out


if __name__ == '__main__' and 'take' in sys.argv: take()
