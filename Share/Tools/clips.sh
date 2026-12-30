#!/bin/bash
# Films the clips of Tabi's lesson cards from the built game. Usage: Share/Tools/clips.sh [id...]   (all of them without a name)
# The scenes are in ArtSource/clips.csv, the clips land in Assets/BloomGame/Resources/Lessons. Run it again when Sumi, an enemy or a guardian looks different.
R=$(cd "$(dirname "$0")/../.." && pwd); G=${BLOOM:-$R/Builds/Mac/Bloom.app}/Contents/MacOS/Bloom; O=${OUT:-$R/Assets/BloomGame/Resources/Lessons}; W=$(mktemp -d); mkdir -p "$O"; bad=0
film() {
  local row=$1 id=${1%%;*} d=$W/${1%%;*}; mkdir -p "$d"
  "$G" -batchmode -logFile "$d/log.txt" -bloomcapture "$d" -bloommode clip -bloomcards "$row" -bloomevery 2 -bloomticks 900 -bloomwidth 960 </dev/null >/dev/null 2>&1 & local p=$!
  for i in $(seq 1 400); do kill -0 $p 2>/dev/null || break; grep -q Exception "$d/log.txt" 2>/dev/null && kill $p; sleep .2; done; kill $p 2>/dev/null
  if [ ! -f "$d/keys.json" ]; then echo "FAILED $id: $(grep -m1 -A2 Exception "$d/log.txt" | tr '\n' ' ')"; return; fi
  ffmpeg -nostdin -y -loglevel error -framerate 30 -start_number 30 -i "$d/%04d.jpg" -vf scale=640:360:flags=lanczos -c:v libvpx -b:v 560k -crf 26 -deadline good -cpu-used 4 -threads 2 -auto-alt-ref 1 -an -pix_fmt yuv420p "$O/$id.webm" && cp "$d/keys.json" "$O/$id.keys.json" && echo "$id $(du -k "$O/$id.webm" | cut -f1) KB"
}
n=0; while IFS= read -r row; do id=${row%%;*}; [ "$id" = id ] || [ -z "$id" ] && continue; [ $# -gt 0 ] && ! printf '%s\n' "$@" | grep -qx "$id" && continue; film "$row" & n=$((n+1)); [ $((n % ${JOBS:-4})) = 0 ] && wait; done < "$R/ArtSource/clips.csv"; wait; rm -rf "$W"
