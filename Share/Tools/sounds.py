"""Writes Share/Audio/Review.html, where the user finds out which sounds they do not like: films of fights that play every sound as the game did, and the list of all sounds.
Slots and what they are for come from Assets/BloomGame/Editor/Sounds.csv, the page from sounds.html beside this file. The films and their logs are made by listen.sh; they and the sounds packed for them (data.js) lie in Share/Audio/Review/, outside git."""
from base64 import b64encode
from collections import Counter, defaultdict
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.parse import quote
import csv, html, json, re, statistics, subprocess
root = Path(__file__).resolve().parents[2]; audio = root / 'Share/Audio'; films = audio / 'Review'; game = root / 'Assets/BloomGame'; kinds = {'.wav', '.ogg', '.mp3', '.aif', '.aiff'}
own = sorted(f for f in audio.iterdir() if f.suffix.lower() in kinds); pack = sorted(f for f in (root / 'Assets/ThirdParty').rglob('*') if f.suffix.lower() in kinds)
rows = [l.split(';') for l in (game / 'Editor/Sounds.csv').read_text(encoding='utf8').splitlines()[1:] if l]; slots = [r[0] for r in rows]; esc = html.escape
word = {r[0]: r[1] for r in csv.reader((game / 'Resources/Data/English.csv').read_text(encoding='utf8').splitlines()) if len(r) > 1}

# A few words for each sound, for lists in which the sentence of Sounds.csv would be too long
short = dict(l.split(': ') for l in '''perfect: Perfect dodge
counter: Counter dash
counter_hit: Counter lands
poised: Brush glints
cue: Warning glint
hit: Brush hits
hit_big: Third strike hits
pop: Beaten soldier, rising note
swing_red: Red swing
swing_yellow: Yellow swing
swing_blue: Blue swing
swing_big: White or black swing
dodge: Dodge
hurt: Ink thrown on Sumi
charge: White charge drop
learned: Lesson done
descend: Goddess leaves
white: White strike
ascend: Koto, the Goddess comes
wake: Koto, a colour stirs
stream: Koto, streams of ink
colour: Koto, a colour is hers
restored: Koto, land restored
heal: Healing drops
great: Harp for a perfect answer
right: Koto chord for what is right
flow: Light harp
taiko: Taiko, one blow
taiko_double: Taiko, double blow
splat: Ink splash
water: Small wave
blast: Colour bursts
slam: Heavy blow on the ground
body: Straw thud
block: Parasol blocks
reel: Armour cracks
enemy: Soldier's spear
arrow: Bowstring
birds: Wings
jump: Jump, sleeves
land: Landing
surf: Surfing water
fallen: She falls
final: Koto, the question
chosen: Koto, the answer
boss_down: Koto, guardian beaten
roar_general: Samurai shout
roar_serpent: Dragon roar
roar_wolf: Tiger roar
howl: Wolf howl
wolf_end: Wolf is painted
ui_move: Menu, move
ui_go: Menu, confirm
ui_back: Menu, back
wind: Wind over the valley
swish: Wet bristles
voice_attack: Sumi strikes, voice
voice_hit: Sumi is hit, voice
voice_hurt: Sumi is hurt, voice
voice_jump: Sumi jumps, voice
voice_run: Sumi's breath
tabi_fold: Tabi folds
tabi_warn: Tabi warns
drum: War drum
jar: Jar breaks
find: Something found
step_water: Steps on water
river: River
goo: Wet ooze
goo_off: Ooze slides off
shift: Guardian dissolves
wave: Wave of the flood'''.splitlines())
# What the event in a log line means to somebody who plays
why = dict(l.split(': ') for l in '''StrikeStart: Sumi swings the brush
StrikeActive: her stroke goes off
StrikeHit: the brush hits
SurfHit: she surfs into soldiers
SurfStart: she starts to surf
Touch: ooze comes off a big enemy
Kill: a big enemy falls
Bloom: a beaten soldier turns into ink
BodyHit: a thrown soldier knocks others over
GuardBlock: a parasol soldier blocks
Blast: colour bursts over an area
HeroHurt: Sumi is hit
HeroDead: Sumi falls
Splash: somebody falls into the river
Dodge: she dodges
Cue/0: warning, dodge and counter
Cue/1: warning, dodge only
Cue/2: warning, jump
Cue/3: warning, run out
PerfectDodge/0: a perfect dodge
PerfectDodge/1: a perfect dodge of a heavy blow
Stumble: a dodge from nothing, she slides
Cleared: she jumped over a line
Spite/1: a guardian bristles at a wrong stroke
Spite/0: a guardian is about to strike back
Spite/-1: a guardian strikes back
Counter: she counters
CounterHit: the counter lands
Reel: a counter throws a guardian out of its attack
Great: many beaten with one stroke
Flow: a long combo
Jump: she jumps
Land: she lands
Poised: the brush is ready
WhiteGained: a white charge is earned
Ripe: the Goddess would come now
Ascend: the Goddess comes
Descend: the Goddess leaves
Drum: a drummer drives the soldiers on
Summon: a guardian calls soldiers
EnemyStrike: a soldier strikes
Arrow: an archer shoots
Shift: a guardian turns into paint or back
BossMove: a guardian begins an attack
HazardHit: the blow of a guardian lands
BossHit: a stroke in the perfect colour on an open guardian
BossPhase: a guardian changes its form
Blight/0: a stroke that does nothing to the shell
Blight/1: a little of the shell dissolves
Blight/2: the right thing, a good piece of the shell goes
Blight/3: the shell shows its first cracks
Blight/4: the shell bursts
Blight/5: the shell grows back
Flurry: many quick strokes on an open guardian
FinalOffer: the guardian kneels
FinalPick: the last stroke is chosen
FinalStroke: the last stroke
BossDown: the guardian is beaten
News/Painted: a well fills with colour
News/Done: a well or tree is restored
News/Opened: the way to the guardian opens
News/Boss: the guardian appears'''.splitlines())
none = {'heal': 'white ink heals her', 'tabi_warn': 'Tabi sees an attack coming', 'tabi_fold': 'Tabi changes shape', 'step_water': 'she walks on water'}
parts = {'beat': 'the bell beats', 'rang': 'the bell rings', 'gape': 'a lion opens its mouth', 'false': 'the heron, a false reflection', 'closed': 'the peony closes', 'peck': 'the heron is hit', 'petal': 'a petal is torn off', 'swallowed': 'the lion swallows', 'stream2': 'the river is fouled again', 'dam': 'a soldier blocks the river', 'drop': 'a drop is struck', 'gulp': 'the wolf swallows the moon', 'strain': 'a shape of paint is struck'}


def reason(text, slot):
    w = text.split('/'); k = w[0]
    if k == 'Spite': k = f'Spite/{max(-1, min(1, int(w[2])))}'
    elif k in ('Cue', 'PerfectDodge', 'Blight'): k = f'{k}/{w[2]}'
    elif k == 'News': k = text
    elif k == 'BossPart': return parts.get(w[1]) or 'the riddle: ' + word.get('part.' + w[1], w[1]).strip('.').lower()
    elif k == 'Dream': return 'a scene of the beginning'
    return why.get(k) or none.get(slot) or 'other'


# How much faster or slower than the file a sound was played. The page counts a sound at different speeds as different sounds, because that is how they are heard
steps = [(.62, 'very low'), (.86, 'lower'), (1.17, ''), (1.7, 'higher'), (2.3, 'high'), (99, 'very high')]; step = lambda speed: next(k for k, (top, _) in enumerate(steps) if speed <= top)

# What sounds wrong to somebody who can measure but not hear: as it is, and a proposal. Each sound: slot, loudness (1 as in the game), speed, seconds
notes = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24]; climb = lambda top: [['pop', .8, round(2 ** (notes[k if k <= top else top - (k - top - 1) % 4] / 12), 3), round(k * .075, 3)] for k in range(18)]
doubts = [
    ('pop', 'The note of beaten soldiers climbs too far', 'It rises with every soldier, up to four times its speed, and stays up there. In a full fight {pop}, most of them as a tiny shrill chirp.', climb(10), climb(5), 'The notes stay within one octave.'),
    ('great', 'The harp for a perfect answer is out of tune', 'It comes from a library, and each time the game plays it a little higher or lower at random, so it clashes with the music. You asked for one koto chord or one taiko blow for what is right, and I missed this one. {great}.', [['great', .8, 1, 0], ['great', .8, 1.055, 1.1], ['great', .8, .945, 2.2]], [['taiko', .7, 1, 0], ['taiko', .7, 1.05, 1.1], ['taiko', .7, .97, 2.2]], 'One taiko blow.'),
    ('taiko_double', 'The double taiko drowns the rest', 'It is one of the loudest sounds in the game, and often comes on top of others. {taiko_double} in these films. They begin without any records, so you may hear it less.', [['hit_big', .9, 1, 0], ['taiko_double', 1, 1, .06], ['hit', .9, 1, .5], ['hit', .9, 1, .8]], [['hit_big', .9, 1, 0], ['taiko_double', .5, 1, .06], ['hit', .9, 1, .5], ['hit', .9, 1, .8]], 'Half as loud.'),
    ('wrong', 'A wrong stroke makes four wet sounds at once', 'The blow, the splash, slow ooze and a low thud together say "nothing happened" as loudly as "that was good".', [[s, v, p, t + d] for t in (0, .55, 1.1) for s, v, p, d in (('hit', .78, 1, 0), ('splat', .5, 1, 0), ('goo', .8, .6, 0), ('body', .9, .45, 0))], [[s, v, p, t] for t in (0, .55, 1.1) for s, v, p in (('body', .8, .5), ('swish', .5, .8))], 'Only a dull thud and dry bristles.'),
    ('goo_off', 'Every bit of shell that dissolves squelches', 'It was made for the moment when half the ooze slides off. Played half again as fast, it also answers every small success. {goo_off}.', [['goo_off', .45, p, t] for p, t in ((1.5, 0), (1.45, .5), (1.55, .9), (1.5, 1.5))], [['splat', .7, p, t] for p, t in ((.9, 0), (1, .5), (.95, .9), (.9, 1.5))], 'Your own ink splash, a little lower.'),
    ('roar_serpent', 'One dragon roars for nine guardians', 'The Serpent, Jade, the Carp, the Wave and five others use the same library roar at different speeds. It is as loud as the drum and starts nearly every attack.', [['roar_serpent', .8, 1, 0], ['roar_serpent', .8, 1.25, 1.8]], [['roar_serpent', .4, 1, 0], ['roar_serpent', .4, 1.25, 1.8]], 'Half as loud, until each has a voice of its own.'),
]
titles = {**{k: word['name.' + k] for k in 'general wolf serpent jade heron peony carp lions wave bell'.split()}, 'victory': 'A guardian falls', 'chapter': 'Roads and wells', 'prologue': 'The beginning'}
logs = {k: [l.split(';', 6) for l in (films / f'{k}.csv').read_text(encoding='utf8').splitlines()] for k in titles if (films / f'{k}.csv').exists() and (films / f'{k}.mp4').exists()}
fights = [k for k in logs if k not in ('prologue', 'victory')]; minutes = sum(max(int(l[0]) for l in logs[k]) / 3600 for k in fights) or 1
clips = {}
for r in rows: clips[r[0]] = [f for f in own if re.fullmatch(re.escape(r[0]) + r'(_\d+)?', f.stem)] or [f for f in pack if any(f.name.startswith(p) for p in r[3].split(','))]
mine = {s for s in slots if any(f.parent == audio for f in clips[s])}; missing = [s for s in slots if not clips[s]]
heard = {s: defaultdict(list) for s in slots}; rate = Counter()
for k, log in logs.items():
    for frame, slot, clip, volume, speed, side, text in log:
        if float(speed) > 0 and slot in heard: heard[slot][step(float(speed))].append((float(volume), float(speed), reason(text, slot))); rate[slot] += k in fights
often = lambda s: f'{rate[s] / minutes:.0f} times a minute' if rate[s] / minutes >= 2 else f'about {max(1, round(rate[s] / minutes * 10))} times in ten minutes' if rate[s] else ''


def pack_all():
    names = [f.stem for s in slots for f in clips[s]]; names = list(dict.fromkeys(names)); where = {f.stem: (f, s) for s in slots for f in clips[s]}; loops = {'wind', 'surf', 'river', 'voice_run'}
    def small(n): f, s = where[n]; return b64encode(subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-i', str(f), *(['-ac', '1', '-ar', '32000'] if s in loops else []), '-sample_fmt', 's16', '-compression_level', '8', '-f', 'flac', '-'], capture_output=True, check=True).stdout).decode()
    with ThreadPoolExecutor(8) as pool: data = dict(zip(names, pool.map(small, names)))
    whys, out = [], []
    for k, log in logs.items():
        ev, loop = [], []
        for frame, slot, clip, volume, speed, side, text in log:
            t = round((int(frame) - 60) / 60, 3); assert clip in where, f'{clip} was played but belongs to no slot: run listen.sh again'
            if float(speed) == 0: loop.append([max(t, 0), slot, clip, float(volume)]); continue
            if t < 0: continue
            w = reason(text, slot); whys.append(w) if w not in whys else None; ev.append([t, slots.index(slot), names.index(clip), float(volume), float(speed), float(side), whys.index(w), step(float(speed))])
        out.append({'id': k, 'title': titles[k], 'ev': ev, 'loops': loop})
    (films / 'data.js').write_text('window.SOUNDS=' + json.dumps({'names': names, 'clips': data, 'slots': slots, 'short': [short[s] for s in slots], 'steps': [s[1] for s in steps], 'why': whys, 'films': out, 'of': {s: [f.stem for f in clips[s]] for s in slots}, 'volume': {r[0]: round(float(r[1]) * .9, 3) for r in rows}}, separators=(',', ':')), encoding='utf8')


groups = {1: ('Defence and the koto', 'They decide how the game feels.'), 2: ('Every second', 'You hear these all the time. They must never tire the ear.'), 3: ('Big moments', 'Rewards, white ink, the Goddess.'), 4: ('Supporting sounds', 'Good enough for now.'), 5: ('Voices of the guardians, menus, wind', 'Last.')}
body, n = [], 0
for order, (name, about) in groups.items():
    body.append(f'<section class="group"><h3>{name}</h3><p class="why">{about}</p>')
    for slot, volume, o, _, when, feel in rows:
        if int(o) != order: continue
        n += 1; play = ''.join(f'<button class="play" data-v="{min(1, float(volume))}" data-src="{quote("../../" + str(f.relative_to(root)))}" title="{esc(f.name)}" aria-label="Play {slot} {k + 1}">{k + 1}</button>' for k, f in enumerate(clips[slot]))
        ways = sorted((x for x in heard[slot].items() if len(x[1]) > 1 and (x[0] != 2 or len(heard[slot]) > 1)), key=lambda x: -len(x[1]))[:4]
        live = ''.join(f'<li><button class="as" data-slot="{slot}" data-v="{statistics.median(v[0] for v in x):.3f}" data-p="{statistics.median(v[1] for v in x):.3f}">{(steps[k][1] or "as it is").capitalize()}</button> {esc(Counter(v[2] for v in x).most_common(1)[0][0])}</li>' for k, x in ways)
        body.append(f'''<article data-slot="{slot}" data-rate="{rate[slot] / minutes:.2f}" data-own="{int(slot in mine)}"><div class="what"><h4>{esc(short[slot])}</h4><p>{esc(when)}</p><p class="small"><code>{slot}</code> {"your file" if slot in mine else "from the library"}{" · in fights " + often(slot) if often(slot) else ""}</p>{f'<ul class="ways">{live}</ul>' if live else ''}<p class="last" hidden></p></div>
<div class="act"><div class="plays">{play}</div><div class="pick" role="group" aria-label="Verdict">{''.join(f'<button data-pick="{v}" aria-pressed="false">{v}</button>' for v in ("Keep", "Change", "New"))}</div><input placeholder="Note" aria-label="Note for {slot}"></div></article>''')
    body.append('</section>')
fill = lambda s: re.sub(r'\{(\w+)\}', lambda m: often(m[1]), s); cards = []
for key, title, text, now, then, offer in doubts:
    cards.append(f'''<article class="doubt" data-doubt="{key}" data-title="{esc(title)}"><h3>{esc(title)}</h3><p>{esc(fill(text))}</p><div class="ab"><button data-ab='{json.dumps(now)}'>As it is</button><button data-ab='{json.dumps(then)}'>My proposal</button><span>{esc(offer)}</span></div>
<div class="pick" role="group" aria-label="Choice">{''.join(f'<button data-pick="{v}" aria-pressed="false">{v}</button>' for v in ("Leave it", "Take the proposal", "Neither"))}</div></article>''')
if logs: pack_all()
page = (Path(__file__).parent / 'sounds.html').read_text(encoding='utf8').replace('<!--LIST-->', ''.join(body)).replace('<!--DOUBTS-->', ''.join(cards)).replace('<!--FILMS-->', ''.join(f'<button data-film="{k}" aria-pressed="false">{titles[k]}</button>' for k in logs))
(audio / 'Review.html').write_text(page, encoding='utf8'); print(n, 'sounds,', len(logs), 'films,', 'missing: ' + ', '.join(missing) if missing else 'none missing')
