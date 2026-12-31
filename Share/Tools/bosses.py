#!/usr/bin/env python3
"""Turns Share/Design/Bosses.md into Share/Design/Bosses.html, a page to go through the guardians one by one and mark them. Run it again after changing the text; marks and notes stay in the browser."""
import html, json, pathlib, re

here = pathlib.Path(__file__).resolve().parent.parent / "Design"
text = (here / "Bosses.md").read_text(encoding="utf8")


def rich(s):
    s = html.escape(s, quote=False)
    s = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", s)
    s = re.sub(r"`(.+?)`", r"<code>\1</code>", s)
    return re.sub(r"\*(.+?)\*", r"<i>\1</i>", s)


bosses, world, about, boss = [], "", "", None
for line in text.split("\n"):
    if line.startswith("# "): world, about, boss = line[2:], "", None
    elif m := re.match(r"### (\d+)\. (.+)", line):
        boss = dict(n=int(m[1]), name=m[2], world=world, about=about, tags="", look="", rows=[]); bosses.append(boss)
    elif boss is None: about = about or ("" if line.startswith(("#", "|", "-")) else rich(line))
    elif line.startswith("- "):
        label, rest = re.match(r"- \*\*(.+?):\*\* (.+)", line).groups(); boss["rows"].append((label, rich(rest[0].upper() + rest[1:])))
    elif line.startswith("*"): boss["tags"] = line.strip("*")
    elif line and not line.startswith("---"): boss["look"] = rich(line)
assert [b["n"] for b in bosses] == list(range(1, len(bosses) + 1)) and len(bosses) == 30, "the guardians are not numbered from 1 to 30"
for b in bosses:
    names = " ".join(r[0] for r in b["rows"])
    for need in ("Learn", "First part", "Second part", "Shape", "Closed until", "Second wash", "Third wash", "Opens", "Made of"): assert need in names, f"{b['name']} has no '{need}'"

worlds = list(dict.fromkeys(b["world"] for b in bosses))
tint = dict(zip(worlds, ("#2f8f6b", "#2559b8", "#8a6a1e", "#c9861a", "#6b6577", "#c23b2e")))
first, more = ("Learn", "Closed until"), ("Second wash", "Third wash", "Opens", "Made of")


def card(b):
    row = lambda r: f"<dt>{html.escape(r[0])}</dt><dd>{r[1]}</dd>"
    top = "".join(row(r) for name in first for r in b["rows"] if r[0] == name)
    body = "".join(row(r) for r in b["rows"] if r[0] not in first + more)
    rest = "".join(row(r) for r in b["rows"] if r[0] in more)
    marks = "".join(f'<label class="{v}"><input type="radio" name="m{b["n"]}" value="{v}"><span>{t}</span></label>' for v, t in (("love", "Love it"), ("keep", "Keep"), ("change", "Change"), ("cut", "Cut")))
    return f'''<article id="b{b['n']}" data-n="{b['n']}" data-world="{html.escape(b['world'])}" style="--tint:{tint[b['world']]}">
<header><h3><span class="n">{b['n']}</span>{html.escape(b['name'])}</h3><p class="tags">{html.escape(b['tags'])}</p><p>{b['look']}</p></header>
<dl class="top">{top}</dl><dl>{body}</dl><details><summary>Harder washes, what it opens, what it takes to build</summary><dl>{rest}</dl></details>
<fieldset><legend>Your verdict on {html.escape(b['name'])}</legend>{marks}<textarea aria-label="Note on {html.escape(b['name'])}" placeholder="What would you change?" rows="1"></textarea></fieldset></article>'''


groups = "".join(f'<section data-world="{html.escape(w)}" style="--tint:{tint[w]}"><h2>{html.escape(w)}</h2><p class="about">{next(b["about"] for b in bosses if b["world"] == w)}</p><div class="cards">{"".join(card(b) for b in bosses if b["world"] == w)}</div></section>' for w in worlds)
names = json.dumps({b["n"]: b["name"] for b in bosses}, ensure_ascii=False)
filters = "".join(f'<button data-show="{html.escape(w)}" style="--tint:{tint[w]}">{html.escape(w)}</button>' for w in worlds)
(here / "Bosses.html").write_text(f'''<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Bloom: thirty guardians</title>
<style>
@font-face {{ font-family: Brush; src: url("../Fonts/{next((p.name for p in sorted((here.parent / "Fonts").glob("*.[ot]tf"))), "none")}"); }}
:root {{ --paper: #f4ecdb; --card: #fbf6ea; --ink: #221d26; --soft: #6a6170; --line: #d8cbb2; }}
* {{ box-sizing: border-box; }}
body {{ margin: 0; background: var(--paper); color: var(--ink); font: 16px/1.5 Georgia, "Iowan Old Style", serif; }}
main {{ max-width: 1380px; margin: 0 auto; padding: 40px 24px 140px; }}
h1, h2, h3 {{ font-family: Brush, Georgia, serif; font-weight: 400; line-height: 1.15; margin: 0; }}
h1 {{ font-size: 46px; }} h2 {{ font-size: 34px; color: var(--tint); margin-top: 56px; }} h3 {{ font-size: 25px; }}
.lead {{ max-width: 68ch; }} .about {{ color: var(--soft); margin: 4px 0 18px; max-width: 68ch; }}
.cards {{ display: grid; grid-template-columns: repeat(auto-fill, minmax(min(100%, 400px), 1fr)); gap: 18px; align-items: start; }}
article {{ background: var(--card); border: 1px solid var(--line); border-top: 5px solid var(--tint); padding: 18px 20px 14px; }}
article[data-mark=cut] {{ opacity: .55; }} article[data-mark=love] {{ outline: 2px solid var(--tint); }}
article p {{ margin: 6px 0; }} .n {{ color: var(--tint); margin-right: .4em; }} .tags {{ color: var(--soft); font-size: 14px; }}
dl {{ margin: 10px 0; }} dt {{ font-weight: 700; font-size: 14px; color: var(--tint); margin-top: 8px; }} dd {{ margin: 0; }}
.top {{ border-left: 3px solid var(--tint); padding-left: 12px; }} .top dt {{ margin-top: 4px; }}
summary {{ cursor: pointer; color: var(--soft); font-size: 15px; padding: 4px 0; }}
fieldset {{ border: 0; border-top: 1px solid var(--line); margin: 12px 0 0; padding: 12px 0 0; display: flex; flex-wrap: wrap; gap: 6px; }}
legend {{ position: absolute; clip-path: inset(50%); width: 1px; height: 1px; overflow: hidden; }}
label input {{ position: absolute; opacity: 0; }} label span {{ display: inline-block; padding: 6px 12px; border: 1px solid var(--line); cursor: pointer; font-size: 15px; }}
label input:checked + span {{ background: var(--tint); color: #fff; border-color: var(--tint); }} label input:focus-visible + span, button:focus-visible, textarea:focus-visible, summary:focus-visible {{ outline: 2px solid var(--ink); outline-offset: 2px; }}
textarea {{ flex: 1 1 100%; font: inherit; font-size: 15px; background: #fff; border: 1px solid var(--line); padding: 7px 10px; resize: vertical; color: inherit; field-sizing: content; min-height: 38px; }}
.bar {{ position: fixed; inset: auto 0 0 0; background: var(--ink); color: var(--paper); padding: 10px 24px; display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }}
button {{ font: inherit; font-size: 15px; padding: 7px 13px; border: 1px solid #5b5261; background: none; color: inherit; cursor: pointer; }}
.bar button.on {{ background: var(--tint, #fff); border-color: var(--tint, #fff); color: #fff; }} .bar .all.on {{ background: var(--paper); color: var(--ink); }}
#copy {{ margin-left: auto; background: #c23b2e; border-color: #c23b2e; color: #fff; }} #sum {{ font-size: 15px; }}
</style></head><body><main>
<h1>Thirty guardians</h1>
<p class="lead">Six worlds after the valley, five guardians each. In a run you visit two worlds and meet three guardians in each. Mark every guardian and write down what you would change. Your marks stay in this browser. <b>Copy for Claude</b> puts them on the clipboard; paste them into our conversation.</p>
<p class="lead">The masters come from your own notes. The other 24 are new.</p>
{groups}</main>
<div class="bar"><button class="all on" data-show="">All</button>{filters}<span id="sum" aria-live="polite"></span><button id="copy">Copy for Claude</button></div>
<script>
const names = {names}, key = "bloom-guardians", state = JSON.parse(localStorage.getItem(key) || "{{}}"), $ = (q, e = document) => [...e.querySelectorAll(q)];
function sum() {{ const n = {{ love: 0, keep: 0, change: 0, cut: 0 }}; for (const s of Object.values(state)) if (s.mark) n[s.mark]++; const done = Object.values(n).reduce((a, b) => a + b); document.getElementById("sum").textContent = `${{done}} of 30 marked`; }}
for (const a of $("article")) {{
  const n = a.dataset.n, s = state[n] ||= {{}}, note = a.querySelector("textarea"); if (s.mark) {{ a.dataset.mark = s.mark; a.querySelector(`input[value=${{s.mark}}]`).checked = true; }} note.value = s.note || "";
  const save = () => {{ localStorage.setItem(key, JSON.stringify(state)); sum(); }}; for (const i of $("input", a)) i.onchange = () => {{ s.mark = a.dataset.mark = i.value; save(); }}; note.oninput = () => {{ s.note = note.value; save(); }};
}}
sum();
for (const b of $(".bar [data-show]")) b.onclick = () => {{ for (const x of $(".bar [data-show]")) x.classList.toggle("on", x === b); for (const s of $("section")) s.hidden = b.dataset.show && s.dataset.world !== b.dataset.show; scrollTo(0, 0); }};
document.getElementById("copy").onclick = async e => {{
  const say = {{ love: "LOVE", keep: "keep", change: "CHANGE", cut: "CUT" }}, lines = Object.entries(names).filter(([n]) => state[n]?.mark || state[n]?.note).map(([n, name]) => `${{n}}. ${{name}}: ${{say[state[n].mark] || "no mark"}}${{state[n].note ? ". " + state[n].note : ""}}`);
  const text = "Guardians:\\n" + (lines.join("\\n") || "nothing marked yet"), b = e.target; try {{ await navigator.clipboard.writeText(text); }} catch {{ const t = document.createElement("textarea"); t.value = text; document.body.append(t); t.select(); document.execCommand("copy"); t.remove(); }} b.textContent = "Copied"; setTimeout(() => b.textContent = "Copy for Claude", 1600);
}};
</script></body></html>
''', encoding="utf8")
print(len(bosses), "guardians in", len(worlds), "worlds ->", here / "Bosses.html")
