"""Plays a koto: computes every plucked string and writes the chords and arpeggios of the game into Share/Audio.

Usage: /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Share/Tools/koto.py [-- folder]      (Blender only lends its numpy)

Everything is written in F with the notes F G Bb C Eb, which are the notes the prologue's song leans on and which sound right over major and minor alike.
In the game Sfx turns them to the key of the song that is playing (`key` in Music.json).
"""
import math, sys, wave
from pathlib import Path
import numpy as np

SR = 48000
OUT = Path(sys.argv[sys.argv.index('--') + 1]) if '--' in sys.argv else Path(__file__).resolve().parents[1] / 'Audio'
NAMES = {'C': 0, 'Db': 1, 'D': 2, 'Eb': 3, 'E': 4, 'F': 5, 'Gb': 6, 'G': 7, 'Ab': 8, 'A': 9, 'Bb': 10, 'B': 11}
hz = lambda n: 440 * 2 ** ((NAMES[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)


def string(note, force=1.0, long=4.0, press=0.0, seed=0):
    """One string, plucked with an ivory pick close to the bridge. press: the left hand leans on the string afterwards and lets it sing (in cents)."""
    r = np.random.default_rng(seed * 7919 + int(hz(note) * 10)); f0 = hz(note); n = int(long * SR); t = np.arange(n) / SR; out = np.zeros(n)
    at = .115 + .02 * r.random()                              # where along the string the pick strikes
    glide = 1 + .0035 * force * np.exp(-t / .045)             # a hard pluck stretches the string, so the note begins a little sharp
    if press: glide = glide * 2 ** (press / 1200 * np.clip((t - .30) / .5, 0, 1) * np.sin(2 * np.pi * 5.1 * (t - .30)) * (t > .30))
    turn = 2 * np.pi * np.cumsum(glide) / SR
    for k in range(1, 60):
        f = k * f0 * math.sqrt(1 + 7e-5 * k * k)              # stiff strings: high partials are a little too high
        if f > 15000: break
        amp = abs(math.sin(math.pi * k * at)) / k ** (1.32 - .30 * force) * (1 if k > 1 else .55)
        ring = 3.7 * (261 / f0) ** .28 / (1 + (f / 950) ** .92)      # seconds until a thousandth is left, as measured in the plucked notes of the user's songs
        ring *= r.uniform(.85, 1.15); a = r.uniform(.55, .8); w = turn * f; p = r.uniform(0, 6.28)
        # each string swings in two planes: one is damped by the bridge at once, the other sings on, a hair out of tune
        out += amp * (a * np.exp(-6.9 * t / (ring * .33)) * np.sin(w + p) + (1 - a) * np.exp(-6.9 * t / ring) * np.sin(w * (1 + r.uniform(-1, 1) * 3e-4) + p))
    m = int(.012 * SR); tick = r.normal(size=m) * np.exp(-np.arange(m) / (.0016 * SR)); tick = np.convolve(tick, np.array([-.25, .5, -.25]), 'same')
    out[:m] += tick * .34 * force; rise = int(.0012 * SR); out[:rise] *= np.linspace(0, 1, rise); end = int(.05 * SR); out[-end:] *= np.linspace(1, 0, end)
    return out * (.35 + .65 * force)


def filtered(x, ir):
    n = 1 << (len(x) + len(ir) - 1).bit_length(); return np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)[:len(x) + len(ir) - 1]


def body():
    """The long hollow box of paulownia wood."""
    r = np.random.default_rng(3); n = int(.16 * SR); t = np.arange(n) / SR; ir = np.zeros(n); ir[0] = 1
    for f, q, a in ((108, 14, .030), (196, 16, .045), (287, 18, .050), (402, 20, .050), (548, 22, .044), (731, 24, .036), (985, 26, .030), (1320, 26, .022), (1780, 28, .016), (2450, 30, .011), (3300, 30, .008)):
        f *= r.uniform(.98, 1.02); ir += a * np.exp(-t * math.pi * f / q) * np.sin(2 * math.pi * f * t + r.uniform(0, 6.28))
    return ir


def room(seed, long=1.7):
    """A wooden hall with paper walls: warm, and gone soon."""
    r = np.random.default_rng(seed); n = int(long * SR); t = np.arange(n) / SR; x = r.normal(size=n); F = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); low = np.fft.irfft(F / (1 + (f / 1500) ** 2) * (f > 160), n); high = np.fft.irfft(F * (f > 1500) / (1 + (f / 5200) ** 4), n)
    tail = low * np.exp(-6.9 * t / long) + .55 * high * np.exp(-6.9 * t / (long * .45)); tail *= np.clip((t - .012) / .02, 0, 1)
    for d, a in ((.017, .30), (.026, .22), (.039, .16)): tail[int((d + .004 * r.random()) * SR)] += a * 14
    return tail / np.sqrt((tail ** 2).sum())


BOX = body(); LEFT, RIGHT = room(11), room(12)


def play(name, notes, long, wet=.20, peak=.78, stereo=True):
    """notes: (when, note, force) or (when, note, force, press). Low strings lie on the left, high ones on the right, as for the player."""
    dry = np.zeros((2, int(long * SR)))
    for k, (at, note, force, *press) in enumerate(notes):
        s = string(note, force, min(long - at, 5.2), press[0] if press else 0, k + 1); i = int(at * SR); s = s[:dry.shape[1] - i]; side = np.clip((math.log2(hz(note) / 349) + .3) * .30, -.55, .55); dry[0, i:i + len(s)] += s * math.cos((side + 1) * math.pi / 4); dry[1, i:i + len(s)] += s * math.sin((side + 1) * math.pi / 4)
    n = dry.shape[1]; both = np.stack([filtered(c, BOX)[:n] for c in dry]); mid = both.mean(0); level = np.sqrt((mid ** 2).mean())
    for c, ir in ((0, LEFT), (1, RIGHT)): w = filtered(mid * .6 + both[c] * .4, ir)[:n]; both[c] += w * (level / (np.sqrt((w ** 2).mean()) + 1e-9)) * wet
    fade = int(min(.5, long * .2) * SR); both[:, -fade:] *= np.linspace(1, 0, fade) ** 2; both = np.tanh(both / np.abs(both).max() * 1.15); both *= peak / np.abs(both).max()
    data = both.T if stereo else both.mean(0, keepdims=True).T / np.abs(both.mean(0)).max() * peak; OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / (name + '.wav')), 'wb') as f: f.setnchannels(data.shape[1]); f.setsampwidth(2); f.setframerate(SR); f.writeframes((data * 32767).astype('<i2').tobytes())
    print(f'KOTO {name}: {len(notes)} strings, {long} s')


def roll(at, notes, force, gap=.032): return [(at + gap * k, n, force * (.86 + .14 * k / max(1, len(notes) - 1))) for k, n in enumerate(notes)]


def run(at, notes, first, last, soft, loud):
    """The pick sweeps over the strings, faster and louder towards the end."""
    out = []; n = len(notes)
    for k, note in enumerate(notes): u = k / max(1, n - 1); out.append((at, note, soft + (loud - soft) * u)); at += first + (last - first) * u
    return out, at


LADDER = ['F3', 'G3', 'Bb3', 'C4', 'Eb4', 'F4', 'G4', 'Bb4', 'C5', 'Eb5', 'F5', 'G5', 'Bb5', 'C6', 'F6']

# a colour stirs in the thing that holds it: an open chord, spread slowly
play('wake', roll(0, ['F3', 'C4', 'G4', 'C5'], .5, .075), 3.2, .26, .62)
# what the riddle of a guardian wants has been done: one chord, every string at once, and soon gone
for k, notes in enumerate((['F3', 'C4', 'F4', 'C5'], ['Bb3', 'F4', 'Bb4', 'F5'], ['C4', 'G4', 'C5', 'G5'])): play(f'right_{k + 1}', roll(0, notes, .92, .009), 1.4, .14, .72)
# three streams of ink run into the brush, each chord higher and fuller than the last
play('stream_1', roll(0, ['F3', 'C4', 'F4', 'G4'], .62), 2.8)
play('stream_2', roll(0, ['Bb3', 'F4', 'Bb4', 'C5'], .68), 2.8)
play('stream_3', roll(0, ['C4', 'G4', 'C5', 'Eb5', 'G5'], .74), 3.0)
# the colour is hers: the whole hand
play('colour', roll(0, ['F2', 'F3', 'C4', 'F4', 'G4', 'C5', 'F5'], .95, .030) + [(.62, 'G5', .55), (.80, 'F5', .62, 9)], 4.4, .24)
# the colour runs out over the land: a sweep over every string, and a chord where it arrives
sweep, at = run(0, LADDER, .115, .042, .40, .85); play('restored', [(0, 'F2', .8)] + sweep + roll(at + .05, ['F3', 'C4', 'F4', 'C5', 'F5', 'G5'], 1, .024) + [(at + .85, 'C6', .45), (at + 1.12, 'Bb5', .42), (at + 1.40, 'G5', .46), (at + 1.78, 'F5', .6, 10)], 6.2, .26)
# a guardian kneels and three ways to remember it unroll: a question that hangs in the air
play('final', [(0, 'Bb2', .62), (.02, 'F3', .55), (.24, 'C4', .55), (.46, 'F4', .58), (.68, 'Bb4', .60), (.90, 'C5', .62), (1.16, 'G5', .72, 14)], 4.6, .30, .66)
# the answer
play('chosen', [(0, 'F3', .6), (.0, 'C5', .7), (.10, 'F5', .8), (.20, 'C6', .62)], 2.2, .20, .68)
# the last stroke has landed: a long arpeggio up through the strings, and three notes that fall
up, at = run(.0, ['F3', 'C4', 'F4', 'G4', 'Bb4', 'C5', 'F5', 'G5', 'C6', 'F6'], .118, .070, .62, 1)
play('boss_down', roll(0, ['F2', 'C3'], 1, .02) + up + roll(at + .10, ['F2', 'F3', 'C4', 'F4', 'C5', 'F5'], 1, .026) + [(at + 1.05, 'C6', .62), (at + 1.27, 'Bb5', .56), (at + 1.49, 'G5', .58), (at + 1.90, 'F5', .72, 12), (at + 1.90, 'F3', .6)], 6.6, .28, .84)
# she becomes the Goddess, an inkwell is restored: two sweeps and a trembling high string
one, at = run(0, LADDER[:11], .055, .030, .45, .8); two, at = run(at + .10, LADDER[3:], .050, .026, .55, .95)
play('ascend', [(0, 'F2', .9)] + one + two + roll(at + .04, ['F3', 'C4', 'F4', 'G4', 'C5', 'F5'], 1, .020) + [(at + .55 + .085 * k, 'C6' if k % 2 else 'F6', .30 + .03 * k) for k in range(8)] + [(at + 1.35, 'F5', .7, 10)], 5.4, .30, .8)
