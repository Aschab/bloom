#!/bin/bash
# Takes pictures of the fullest moments of fights from the built game into Share/Screenshots: many strokes, many blows announced, many soldiers falling. Usage: Share/Tools/shots.sh [id...]
# Each fight is played twice and is the same both times. The first time nothing is drawn, the game only writes down how much goes on in each frame (AutoPlay.Busy); the second time it draws the best moments.
# The pictures stay out of git, they are made in about a minute. WIDE=3840 makes them larger.
R=$(cd "$(dirname "$0")/../.." && pwd); G=${BLOOM:-$R/Builds/Mac/Bloom.app}/Contents/MacOS/Bloom; O=$R/Share/Screenshots; W=$(mktemp -d); mkdir -p "$O"
ALL=R.boost,R.boost,R.boost,R.a,R.sun,R.tremor,B.boost,B.boost,B.boost,B.a,B.b,Y.boost,Y.boost,Y.boost,Y.a,Y.b,wings,life
# id | pictures | seconds | scene
scenes="general|2|40|-bloommode boss -bloomcleared general++ -bloomarmy 220 -bloomscript RYBWRYRBWBRRYFRYBRYB
wolf|2|40|-bloommode boss -bloomcleared wolf++ -bloomarmy 200 -bloomscript BBYWRRYBKRYBWYYR
serpent|2|40|-bloommode boss -bloomcleared serpent++ -bloomarmy 200 -bloomscript YRBWRBYRFBYRYRB
jade|1|40|-bloommode boss -bloomcleared jade++ -bloomarmy 180 -bloomscript RRYWBYRBYKRYB
peony|1|40|-bloommode boss -bloomcleared peony++ -bloomarmy 220 -bloomscript YYRWRYBRFRYB
lions|2|40|-bloommode boss -bloomcleared lions++ -bloomarmy 220 -bloomscript RBYWYRBBRKRYB
wave|1|40|-bloommode boss -bloomcleared wave++ -bloomarmy 200 -bloomscript BRYWRYBFRRYB
mother|1|40|-bloommode boss -bloomcleared mother++ -bloomarmy 180 -bloomscript RYBWBYRRYB
empress|1|40|-bloommode boss -bloomcleared empress++ -bloomarmy 200 -bloomscript RYBWRYBFRYB
goddess|2|30|-bloommode free -bloomarmy 400 -bloomscript FRYBRYBRRYYBB
crowd|2|30|-bloommode free -bloomarmy 440 -bloomscript RRYWBYRWRYBKRYB"
play() { local id=$1 s=$2; shift 2; mkdir -p "$W/$id"; perl -e 'alarm shift; exec @ARGV' 90 "$G" -batchmode -logFile "$W/$id/log.txt" -bloomcapture "$W/$id" -bloomwash 2 -bloomwheel $ALL -bloomticks $((s * 60)) "$@" </dev/null >/dev/null 2>&1; grep -m1 -A2 Exception "$W/$id/log.txt"; }
shoot() {
  IFS='|' read -r id n s args <<< "$1"; play "$id" "$s" $args -bloombusy yes -bloomevery 4999 -bloomwidth 320
  local best; best=$(python3 - "$W/$id/busy.csv" "$n" <<'P'
import sys
rows = [list(map(int, l.split(';'))) for l in open(sys.argv[1])]; much = lambda r: min(r[1], 24) * 1.0 + min(r[2], 8) * 2.2 + min(r[3], 8) * 2.6 + r[4] * 7 + r[5] * 4 + (4 if r[1] and r[2] + r[3] and r[4] else 0)
took = []
for r in sorted((r for r in rows if r[0] > 240), key=much, reverse=True):
    if all(abs(r[0] - t[0]) > 200 for t in took): took.append(r)
    if len(took) == int(sys.argv[2]): break
print(','.join(str(r[0]) for r in sorted(took))); print(' '.join(f'frame {r[0]}: {r[1]} falling, {r[2]} blows and {r[3]} zones announced' for r in took), file=sys.stderr)
P
  ) || { echo "FAILED $id"; return; }
  play "$id" "$((${best##*,} / 60 + 1))" $args -bloomframes "$best" -bloomwidth "${WIDE:-2560}"; local k=1; for f in ${best//,/ }; do mv "$W/$id/$(printf %04d "$f").jpg" "$O/${id}_$k.jpg" && echo "${id}_$k.jpg"; k=$((k+1)); done
}
n=0; while IFS= read -r row; do [ $# -gt 0 ] && ! printf '%s\n' "$@" | grep -qx "${row%%|*}" && continue; shoot "$row" & n=$((n+1)); [ $((n % ${JOBS:-4})) = 0 ] && wait; done <<< "$scenes"; wait; rm -rf "$W"
