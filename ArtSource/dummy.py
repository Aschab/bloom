"""A mannequin that moves like Sumi, for looking at animation without building her. `blender -b -P dummy.py -- takes out.png Name Name ...`"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bloomrig import *
import mocap


def body(rig):
    m = Mesh(); skin, red, ink, white = srgb('f0c9a4'), srgb('cf3a2b'), srgb('2a2630'), srgb('f3ead6'); b = rig.bones
    def limb(n, r0, r1, c): _, h, t = b[n]; m.tube([(h, r0, r0, n), (t, r1, r1, n)], c, sides=7)
    for s in ('Left', 'Right'):
        blue = srgb('3b6fc4') if s == 'Left' else ink
        limb(s + 'UpperArm', .05, .042, white); limb(s + 'LowerArm', .042, .03, white); limb(s + 'Hand', .035, .03, skin); limb(s + 'UpperLeg', .085, .065, red); limb(s + 'LowerLeg', .065, .05, blue); _, h, t = b[s + 'Foot']; m.box((h[0], .045, .05), (.08, .07, .24), blue, s + 'Foot')
    limb('Hips', .12, .11, red); limb('Spine', .11, .12, white); limb('Chest', .13, .12, white); limb('Neck', .045, .045, skin); m.ball((0, 1.58, .01), .11, skin, 'Head'); m.ball((0, 1.60, -.04), .115, ink, 'Head'); m.box((0, 1.57, .115), (.03, .03, .03), red, 'Head')
    x, y = .9, .6; m.tube([((x, y - .58, 0), .018, .018, 'Weapon'), ((x, y + .55, 0), .02, .02, 'Weapon')], ink, sides=6); m.tube([((x, y + .55, 0), .06, .06, 'Weapon'), ((x, y + .78, 0), .11, .11, 'Weapon'), ((x, y + 1.0, 0), .06, .06, 'Weapon', ink), ((x, y + 1.16, 0), .005, .005, 'Weapon', ink)], white, sides=8)
    return m.build('Dummy', rig)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; what, out, names = a[0], a[1], a[2:]; reset(); rig = Rig(1.0); body(rig); rig._last = {}; n = 10
    if what == 'takes':
        for i, name in enumerate(names):
            for k in range(n): rig.key(mocap.solve(rig, mocap.Pose(name, mocap.length(name) * k / (n - 1))), i * n + k)
        preview(out, range(len(names) * n), size=190, cols=n, dist=5.2, yaw=215)
    else:
        import moves; clips = [c for c in moves.clips(rig) if c['name'] in names or not names]; table = rig.animate(clips)
        shots = []
        for t in table: L = t['end'] - t['start']; shots += [t['start'] + round(L * k / (n - 1)) for k in range(n)]
        preview(out, shots, size=190, cols=n, dist=5.2, yaw=215); print('ROWS', [t['name'] for t in table])
