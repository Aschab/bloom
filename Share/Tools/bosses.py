#!/usr/bin/env python3
"""Writes Share/Design/Bosses.html, the page where the user writes notes on each guardian after fighting it. Order from the menu (Trials.cs), names from English.csv, riddles from the table in Guardians.md, first ideas from Bosses.md. Run it again after changing one of them; notes stay in the browser."""
from pathlib import Path
import csv, html, re
root = Path(__file__).resolve().parents[2]; design = root / 'Share/Design'; game = root / 'Assets/BloomGame'; read = lambda p: p.read_text(encoding='utf8')
word = {r[0]: r[1] for r in csv.reader(read(game / 'Resources/Data/English.csv').splitlines()) if len(r) > 1}
worlds = [re.findall(r'"(\w+)"', w) for w in re.findall(r'new\[\] \{([^}]*)\}', re.search(r'string\[\]\[\] worlds = \{(.*?)\};', read(game / 'Game/Trials.cs'))[1])]


def rich(s):
    s = html.escape(s, quote=False); s = re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', s); s = re.sub(r'`(.+?)`', r'<code>\1</code>', s); return re.sub(r'\*(.+?)\*', r'<i>\1</i>', s)


def one(found, who, where):
    assert len(found) == 1, f'{who} is there {len(found)} times in {where}'; return found[0]


table = [[c.strip() for c in l.strip('|').split('|')] for l in read(design / 'Guardians.md').split('| Guardian | The Blight |')[1].split('\n\n')[0].splitlines()[2:]]
ideas = [(int(n), name, re.findall(r'^- \*\*(.+?):\*\* (.+)$', text, re.M)) for n, name, text in re.findall(r'^### (\d+)\. (.+)\n((?:(?!^#).*\n?)*)', read(design / 'Bosses.md'), re.M)]
assert [i[0] for i in ideas] == list(range(1, 31)), 'the guardians in Bosses.md are not numbered from 1 to 30'
has = lambda who, name: re.search(rf'\b{who}\b', name.lower())
buttons = lambda kind, names: ''.join(f'<button data-{kind}="{v}" aria-pressed="false">{v}</button>' for v in names)
body, n = [], 0
for w, ids in enumerate(worlds):
    body.append(f'<section id="w{w}"><h2>{html.escape(word[f"trial.world.{w}"])}</h2>')
    for who in ids:
        n += 1; name, forms, idea = html.escape(word['name.' + who]), one([r for r in table if has(who, r[0])], who, 'Guardians.md')[2:5], [i for i in ideas if has(who, i[1])]
        assert (design / f'Guardians/{who}.jpg').exists(), f'no picture of {who}'
        paper = f'<details><summary>The first idea on paper</summary><dl>{"".join(f"<dt>{html.escape(a)}</dt><dd>{rich(b[0].upper() + b[1:])}</dd>" for a, b in one(idea, who, "Bosses.md")[2])}</dl></details>' if w else ''
        body.append(f'''<article data-who="{who}" data-name="{name}" data-old="{idea[0][0] if idea else ''}"><img src="Guardians/{who}.jpg" width="640" height="360" loading="lazy" alt="{name} in the game">
<div class="what"><h3><span class="n">{n}</span>{name}</h3><p>{html.escape(word['blight.' + who])}</p><details><summary>How to beat it (spoiler)</summary><ol>{''.join(f'<li>{rich(f[0].upper() + f[1:])}.</li>' for f in forms)}</ol></details>{paper}<p class="old" hidden></p></div>
<div class="act"><div class="pick" role="group" aria-label="Verdict on {name}">{buttons('pick', ('Keep', 'Needs work', 'Drop'))}</div><div class="ask" role="group" aria-label="Did you find the riddle of {name}?"><span>Riddle found?</span>{buttons('riddle', ('Alone', 'With a hint', 'No'))}</div>
<div class="tags" role="group" aria-label="What bothered you about {name}">{buttons('tag', ('Too easy', 'Too hard', 'Too long', 'Unfair', 'Hard to see', 'Like another one'))}</div><textarea rows="3" placeholder="Your notes" aria-label="Notes on {name}"></textarea></div></article>''')
    body.append('</section>')
nav = ''.join(f'<a href="#w{w}">{html.escape(word[f"trial.world.{w}"])}</a>' for w in range(len(worlds)))
page = '''<!DOCTYPE html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Inkfinity guardian notes</title><style>
:root{--paper:#f3ead6;--ink:#1d1a1c;--soft:#6d6459;--line:#cfc2a6;--red:#c62f2a}*{box-sizing:border-box}[hidden]{display:none!important}body{margin:0;background:var(--paper);color:var(--ink);font:16px/1.5 "Iowan Old Style",Palatino,Georgia,serif}
main{max-width:1240px;margin:auto;padding:40px 24px 120px}h1{font-size:40px;line-height:1.1;margin:0 0 12px}h2{font-size:26px;margin:56px 0 0;border-bottom:4px solid var(--ink);padding-bottom:6px}main>p,main>ol{max-width:70ch}main>ol{padding-left:22px}
nav{display:flex;flex-wrap:wrap;gap:6px 18px;margin-top:20px}a{color:inherit;text-decoration-color:var(--red);text-underline-offset:4px}
article{display:grid;grid-template-columns:320px minmax(0,1fr) 350px;gap:24px;padding:24px 0;border-bottom:1px solid var(--line);align-items:start}img{width:100%;height:auto;display:block;border:1px solid var(--ink)}
h3{font-size:21px;line-height:1.25;margin:0}.n{color:var(--soft);margin-right:.5em;font-variant-numeric:tabular-nums}.what p{margin:4px 0 10px;color:var(--soft)}summary{cursor:pointer;padding:4px 0}details ol{margin:4px 0 10px;padding-left:22px}dl{margin:4px 0 10px;font-size:15px}dt{font-weight:bold}dd{margin:0 0 6px}.what .old{border-left:3px solid var(--red);padding-left:10px}
button,textarea{font:inherit;color:inherit}button{cursor:pointer;border:1px solid var(--ink);background:none;padding:4px 10px;min-height:34px}button:hover{background:#e6dabd}[aria-pressed=true],[aria-pressed=true]:hover{background:var(--ink);color:var(--paper)}button:focus-visible,textarea:focus-visible,summary:focus-visible,a:focus-visible{outline:3px solid var(--red);outline-offset:1px}
.pick{display:flex}.pick button{flex:1;margin-right:-1px}.ask,.tags{display:flex;flex-wrap:wrap;gap:4px;align-items:center;margin-top:10px;font-size:14px}.ask span{margin-right:4px;color:var(--soft)}.ask button,.tags button{min-height:30px;padding:2px 9px;border-color:var(--line)}.tags button{border-radius:15px}
textarea{display:block;width:100%;margin-top:10px;padding:7px 10px;border:1px solid var(--line);background:#fbf6ea;resize:vertical;field-sizing:content;min-height:84px}#all{min-height:120px}
footer{position:fixed;inset:auto 0 0;background:var(--ink);color:var(--paper);padding:10px 24px;display:flex;gap:16px;align-items:center;justify-content:center}footer button{border-color:var(--paper)}footer button:hover{background:#40393b}
@media(max-width:1080px){article{grid-template-columns:260px minmax(0,1fr)}.act{grid-column:1/-1}}@media(max-width:620px){article{grid-template-columns:minmax(0,1fr)}}</style>
<main><h1>Your notes on the guardians</h1><p>All COUNT, in the order of the menu. Bodies, maps and sounds are stand-ins, so judge the fight, not the looks.</p>
<ol><li>In the game choose <b>Guardians</b> and fight one. Read nothing here first, so you can tell whether its riddle explains itself.</li><li>Choose a verdict, mark what bothered you and write down what you would change. Everything is optional and stays in this browser.</li><li>Press <b>Copy my notes</b> below and paste them to me, a few guardians at a time if you like.</li></ol><nav aria-label="Worlds">NAV</nav>
BODY<section><h2>All of them</h2><textarea id="all" placeholder="What is true for every fight: the Blight, the eight seconds, the armies, the camera, the pace" aria-label="Notes on all guardians"></textarea></section></main><footer><span id="count" aria-live="polite"></span><button id="copy">Copy my notes</button></footer><script>
const key='bloom-guardian-notes',load=k=>{try{return JSON.parse(localStorage.getItem(k))||{}}catch(e){return {}}},s=load(key),paper=load('bloom-guardians'),rows=[...document.querySelectorAll('article')],used=v=>v&&(v.pick||v.riddle||v.tag?.length||v.note?.trim());
const count=()=>document.getElementById('count').textContent=rows.filter(r=>used(s[r.dataset.who])).length+' of '+rows.length+' with notes',save=()=>{try{localStorage.setItem(key,JSON.stringify(s))}catch(e){}count()};
rows.forEach(r=>{const v=s[r.dataset.who]=s[r.dataset.who]||{},note=r.querySelector('textarea'),show=()=>{for(const k of ['pick','riddle','tag'])r.querySelectorAll('[data-'+k+']').forEach(b=>b.setAttribute('aria-pressed',k==='tag'?(v.tag||[]).includes(b.dataset.tag):v[k]===b.dataset[k]))};
for(const k of ['pick','riddle'])r.querySelectorAll('[data-'+k+']').forEach(b=>b.onclick=()=>{v[k]=v[k]===b.dataset[k]?'':b.dataset[k];show();save()});r.querySelectorAll('[data-tag]').forEach(b=>b.onclick=()=>{const t=b.dataset.tag,l=v.tag||[];v.tag=l.includes(t)?l.filter(x=>x!==t):[...l,t];show();save()});
note.value=v.note||'';note.oninput=()=>{v.note=note.value;save()};show();const o=paper[r.dataset.old];if(o&&(o.mark||o.note)){const p=r.querySelector('.old');p.hidden=false;p.textContent='You marked the idea on paper: '+[o.mark,o.note].filter(Boolean).join('. ')}});
const all=document.getElementById('all');all.value=s.all||'';all.oninput=()=>{s.all=all.value;save()};count();
const flat=t=>t.trim().replace(/\\s*\\n\\s*/g,' / '),text=()=>['Guardian notes',...rows.filter(r=>used(s[r.dataset.who])).map(r=>{const v=s[r.dataset.who];return r.dataset.who+' ('+r.dataset.name+'): '+[v.pick,v.riddle&&'riddle found: '+v.riddle.toLowerCase(),v.tag?.length&&v.tag.join(', ').toLowerCase(),v.note?.trim()&&'"'+flat(v.note)+'"'].filter(Boolean).join('; ')}),...(s.all?.trim()?['all of them: "'+flat(s.all)+'"']:[])].join('\\n');
const c=document.getElementById('copy');c.onclick=async()=>{const t=text();try{await navigator.clipboard.writeText(t)}catch(e){const x=document.createElement('textarea');x.value=t;document.body.append(x);x.select();document.execCommand('copy');x.remove()}c.textContent='Copied';setTimeout(()=>c.textContent='Copy my notes',1500)};
</script></html>'''
(design / 'Bosses.html').write_text(page.replace('COUNT', str(n)).replace('NAV', nav).replace('BODY', ''.join(body)), encoding='utf8'); print(n, 'guardians in', len(worlds), 'worlds')
