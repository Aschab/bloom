"""Run from an extracted copy using Python 3.10+ without optimization."""
from pathlib import Path
import csv,json,re
from collections import Counter
if not __debug__: raise RuntimeError("Run without -O")
root=Path(__file__).resolve().parents[1]
def data(k):return json.loads((root/'Data'/(k+'.json')).read_text(encoding='utf8'))
def table(k):
    with (root/'Data'/(k+'.csv')).open(encoding='utf8',newline='') as f:return list(csv.DictReader(f))
def ids(rows,key='id'):
    s={r[key] for r in rows}
    assert len(s)==len(rows) and all(s), key
    return s
eng=table('English')
keys=ids(eng,'key')
assert all(r['en'] and r['context'] for r in eng)
rules=data('Rules')
assert set(rules['mix'])=={'RB','BR','BG','GB','RG','GR'}
tech=data('Techniques')
ids(tech)
assert Counter(t['colour'] for t in tech)==dict(R=2,B=2,G=2)
for t in tech:
    assert t['name'] in keys and len(t['steps'])==len(t['moveM'])==len(t['timingMs'])==3
    assert min(t['timingMs'])>0
    assert ids(t['paths'])=={t['id']+'.'+x for x in ('a','a1','a2','b','b1','b2')}
    for e in t['paths']:
        assert e['name'] in keys and e['parent']==(e['id'][:-1] if e['id'][-1].isdigit() else t['id'])
u=data('Upgrades')
ids(u)
assert Counter(x['pool'] for x in u)==dict(regular=15,masterpiece=3)
assert all(x['name'] in keys and x['description'] in keys for x in u)
foes=ids(table('Enemies'))
boss=data('Bosses')
assert all('name.'+k in keys for k in foes|ids(boss))
for b in boss:
    moves=ids(b['moves'])
    assert len(b['patterns'])==len(b['phaseStartPct'])
    assert moves=={m for pat in b['patterns'] for m in pat}
    assert all(min(m['timingMs'])>=0 for m in b['moves'])
field=data('Field')
ids(field)
assert sum(i['type']=='well' for i in field)>=rules['run']['wellsRequired']
for md in root.rglob('*.md'):
    s=md.read_text(encoding='utf8')
    for link in re.findall(r'\]\(([^)]+)\)',s):
        assert (md.parent/link).is_file(),(md,link)
    for k in re.findall(r'\bstory\.[a-z]+',s):assert k in keys,k
pics=list((root/'Art').glob('*.png'))
assert len(pics)>=13
for f in pics:
    with f.open('rb') as src:assert src.read(8)==b'\x89PNG\r\n\x1a\n'
print('PASS |',len(keys),'English keys |',len(pics),'art references | 6 techniques, 36 branches, 18 upgrades | IDs, move references and document links')
