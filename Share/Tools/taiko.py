"""Beats a taiko: computes the skin, the body and the stick and writes the drum hits of the game into Share/Audio.

Usage: /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Share/Tools/taiko.py [-- folder]      (Blender only lends its numpy)

`taiko` answers a feat (a combo mark, many beaten with one stroke), `taiko_double` a feat that was never done before.
"""
import math, sys, wave
from pathlib import Path
import numpy as np

SR = 48000
OUT = Path(sys.argv[sys.argv.index('--') + 1]) if '--' in sys.argv else Path(__file__).resolve().parents[1] / 'Audio'


def low(x, f, order=2):
    F = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(F / np.sqrt(1 + (q / f) ** (2 * order)), len(x))


def skin(f0, force, long, seed):
    """One blow on a thick cowhide over a hollowed trunk. A round skin does not ring in whole multiples, so it thuds instead of singing."""
    r = np.random.default_rng(seed); n = int(long * SR); t = np.arange(n) / SR; out = np.zeros(n)
    bend = 1 + .42 * force * np.exp(-t / .020) + .05 * np.exp(-t / .12); turn = 2 * np.pi * np.cumsum(bend) / SR      # a hard blow stretches the skin: the note drops as it settles
    for ratio, amp, ring in ((1, 1, .34), (1.59, .46, .19), (2.14, .30, .13), (2.30, .22, .11), (2.65, .18, .09), (2.92, .13, .075), (3.5, .10, .055), (4.06, .07, .045)):
        out += amp * (1 if ratio == 1 else .6 + .6 * force) * np.exp(-t / (ring * r.uniform(.92, 1.08))) * np.sin(turn * f0 * ratio * r.uniform(.995, 1.005) + r.uniform(0, 1.2))
    slap = low(r.normal(size=n), 1900) * np.exp(-t / .011) * 1.5 * force; wood = np.exp(-t / .008) * np.sin(2 * np.pi * 690 * t) * .20 * force      # the stick meets the skin
    air = low(r.normal(size=n), 260, 3) * np.exp(-t / .10) * 1.1                                                                             # the breath inside the trunk
    x = out + slap + wood + air; k = int(.0008 * SR); x[:k] *= np.linspace(0, 1, k); return np.tanh(x * 1.1 * (.5 + .5 * force))


def hall(x, seed, wet):
    """A yard with wooden walls: a few quick answers and a short dark tail."""
    r = np.random.default_rng(seed); n = int(.7 * SR); t = np.arange(n) / SR; ir = low(r.normal(size=n), 900) * np.exp(-t / .13) * np.clip((t - .012) / .015, 0, 1)
    for d, a in ((.019, .5), (.031, .35), (.047, .25)): ir[int(d * SR)] += a * 3
    ir /= np.sqrt((ir ** 2).sum()); m = 1 << (len(x) + n).bit_length(); w = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:len(x)]; return x + w * wet


def beat(name, blows, long, peak=.86):
    """blows: (when, pitch, force)"""
    n = int(long * SR); dry = np.zeros(n)
    for k, (at, f, force) in enumerate(blows): i = int(at * SR); s = skin(f, force, min(long - at, 1.1), 31 * k + len(name) + int(f)); dry[i:i + len(s)] += s[:n - i] * (.45 + .55 * force)
    both = np.stack([hall(dry, 5, .26), hall(dry, 6, .26)]); fade = int(.12 * SR); both[:, -fade:] *= np.linspace(1, 0, fade) ** 2; both = np.tanh(both / np.abs(both).max() * 1.5); both *= peak / np.abs(both).max()
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / (name + '.wav')), 'wb') as f: f.setnchannels(2); f.setsampwidth(2); f.setframerate(SR); f.writeframes((both.T * 32767).astype('<i2').tobytes())
    print(f'TAIKO {name}: {len(blows)} blows, {long} s')


for k, (f, force) in enumerate(((84, 1), (80, .94), (88, .97)), 1): beat(f'taiko_{k}', [(0, f, force)], .75)
# don-DON: a light stroke that lifts the arm, then the whole weight
for k, (f, gap) in enumerate(((86, .150), (82, .165)), 1): beat(f'taiko_double_{k}', [(0, f * 1.12, .62), (gap, f, 1)], 1.05)
