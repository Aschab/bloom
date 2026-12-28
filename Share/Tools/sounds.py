"""Writes Share/Audio/Review.html, the ordered list of every sound with play buttons, from Assets/BloomGame/Editor/Sounds.csv."""
from pathlib import Path
from urllib.parse import quote
import html, json, re
root = Path(__file__).resolve().parents[2]; audio = root / 'Share/Audio'; kinds = {'.wav', '.ogg', '.mp3', '.aif', '.aiff'}
files = lambda d: sorted(f for f in d.rglob('*') if f.suffix.lower() in kinds) if d.exists() else []
own, pack = files(audio), files(root / 'Assets/ThirdParty')
rows = [l.split(';') for l in (root / 'Assets/BloomGame/Editor/Sounds.csv').read_text(encoding='utf8').splitlines()[1:] if l]
titles = {1: ('Defence', 'The new dodge and counter. These decide how the game feels, so start here.'), 2: ('Every second', 'You hear these all the time. They must never tire the ear.'), 3: ('Big moments and main music', 'Rewards, the Goddess, colour, and the two tracks you hear longest.'), 4: ('Supporting sounds and boss music', 'Good enough for now. Replace when the first three groups are done.'), 5: ('Voices of the bosses, menus, wind', 'Last.')}
body, n, missing = [], 0, []
for order in sorted(titles):
    name, why = titles[order]; body.append(f'<section><h2>{order}. {name}</h2><p class="why">{why}</p>')
    for slot, volume, o, placeholder, when, feel in rows:
        if int(o) != order: continue
        n += 1; mine = [f for f in own if re.fullmatch(re.escape(slot) + r'(_\d+)?', f.stem)]; clips = mine or [f for f in pack if any(f.name.startswith(p) for p in placeholder.split(','))]
        if not clips: missing.append(slot)
        play = ''.join(f'<button class="play" data-v="{min(1, float(volume))}" data-src="{quote(("../../" + str(f.relative_to(root))))}" title="{html.escape(f.name)}" aria-label="Play {slot} {k + 1}">{k + 1}</button>' for k, f in enumerate(clips))
        body.append(f'''<article data-slot="{slot}"><div class="n">{n}</div><div class="what"><h3>{html.escape(when)}</h3><p>{html.escape(feel)}</p><code>{slot}.wav</code><span class="src">{"your file" if mine else "placeholder"}</span></div>
<div class="act"><div class="plays">{play}</div><div class="pick" role="group" aria-label="Verdict">{''.join(f'<button data-pick="{v}" aria-pressed="false">{v}</button>' for v in ("Keep", "Change", "New"))}</div><input placeholder="Note" aria-label="Note for {slot}"></div></article>''')
    body.append('</section>')
page = '''<!DOCTYPE html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Bloom sound review</title><style>
:root{--paper:#f3ead6;--ink:#1d1a1c;--soft:#6d6459;--line:#cfc2a6;--red:#c62f2a}*{box-sizing:border-box}body{margin:0;background:var(--paper);color:var(--ink);font:16px/1.5 "Iowan Old Style",Palatino,Georgia,serif}
main{max-width:1040px;margin:auto;padding:40px 24px 120px}h1{font-size:40px;line-height:1.1;margin:0 0 12px}h2{font-size:26px;margin:56px 0 0;border-bottom:4px solid var(--ink);padding-bottom:6px}.why{color:var(--soft);margin:8px 0 8px}ol{padding-left:22px;max-width:70ch}
article{display:grid;grid-template-columns:36px 1fr 300px;gap:16px;padding:16px 0;border-bottom:1px solid var(--line)}.n{font-weight:bold;color:var(--soft);font-variant-numeric:tabular-nums}h3{font-size:18px;margin:0}article p{margin:2px 0 6px;color:var(--soft)}
code{font:13px ui-monospace,Menlo,monospace;background:#e6dabd;padding:2px 6px}.src{font-size:13px;color:var(--soft);margin-left:8px}button,input{font:inherit;color:inherit}button{cursor:pointer;border:1px solid var(--ink);background:none;padding:4px 10px;min-height:34px}button:hover{background:#e6dabd}button:focus-visible,input:focus-visible{outline:3px solid var(--red);outline-offset:1px}
.plays{display:flex;flex-wrap:wrap;gap:4px;margin-bottom:8px}.play{min-width:36px;border-radius:18px;padding:4px 0}.play.on{background:var(--red);border-color:var(--red);color:#fff}.pick{display:flex}.pick button{flex:1;margin-left:-1px}.pick [aria-pressed=true]{background:var(--ink);color:var(--paper)}input{width:100%;margin-top:8px;padding:5px 8px;border:1px solid var(--line);background:#fbf6ea}
footer{position:fixed;inset:auto 0 0;background:var(--ink);color:var(--paper);padding:10px 24px;display:flex;gap:16px;align-items:center;justify-content:center}footer button{border-color:var(--paper)}footer button:hover{background:#40393b}@media(max-width:760px){article{grid-template-columns:28px 1fr}.act{grid-column:2}}</style>
<main><h1>Sounds and music to review</h1><p>In the order I would work. Sounds play at the volume they have in the game. A round button plays one variation; press it again to stop.</p>
<ol><li>Listen from the top and choose <b>Keep</b>, <b>Change</b> (right idea, wrong sound) or <b>New</b>.</li><li>Press <b>Copy my review</b> below and paste it to me.</li><li>To replace a sound, save yours in <code>Share/Audio/</code> with the name shown. For variations use <code>hit_1.wav</code>, <code>hit_2.wav</code>. Then in Unity choose Bloom &gt; Rebuild art and arena.</li></ol>
<p>WAV, 48 kHz, no silence at the start, peaks around -3 dB. One-shots in mono, music in stereo. Loops must join without a click.</p>BODY</main><footer><span id="count"></span><button id="copy">Copy my review</button></footer><script>
const key='bloom-sounds';let s={};try{s=JSON.parse(localStorage.getItem(key))||{}}catch(e){}const save=()=>{try{localStorage.setItem(key,JSON.stringify(s))}catch(e){}count()},all=[...document.querySelectorAll('article')];let a=null,on=null;
function stop(){if(a)a.pause();if(on)on.classList.remove('on');a=on=null}
document.querySelectorAll('.play').forEach(b=>b.onclick=()=>{const same=b===on;stop();if(same)return;a=new Audio(b.dataset.src);a.volume=+b.dataset.v;on=b;b.classList.add('on');a.onended=stop;a.play().catch(()=>{stop();b.textContent='?';b.title='Could not play this file'})});
all.forEach(r=>{const id=r.dataset.slot,v=s[id]=s[id]||{},p=[...r.querySelectorAll('[data-pick]')],i=r.querySelector('input'),show=()=>p.forEach(b=>b.setAttribute('aria-pressed',b.dataset.pick===v.pick));i.value=v.note||'';show();p.forEach(b=>b.onclick=()=>{v.pick=v.pick===b.dataset.pick?'':b.dataset.pick;show();save()});i.oninput=()=>{v.note=i.value;save()}});
function count(){document.getElementById('count').textContent=all.filter(r=>s[r.dataset.slot].pick).length+' of '+all.length+' reviewed'}count();
const c=document.getElementById('copy');c.onclick=async()=>{const t=all.map(r=>[r.dataset.slot,s[r.dataset.slot]]).filter(([,v])=>v.pick||v.note).map(([k,v])=>k+': '+[v.pick,v.note].filter(Boolean).join(', ')).join('\\n')||'Nothing reviewed yet';try{await navigator.clipboard.writeText(t);c.textContent='Copied'}catch(e){prompt('Copy this',t)}setTimeout(()=>c.textContent='Copy my review',1500)};
</script></html>'''
(audio / 'Review.html').write_text(page.replace('BODY', ''.join(body)), encoding='utf8'); print(n, 'sounds,', 'missing: ' + ', '.join(missing) if missing else 'none missing')
