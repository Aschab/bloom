#!/bin/bash
# Films fights from the built game with everything that sounds in them, for Share/Audio/Review.html. Usage: Share/Tools/listen.sh [id...]   (all of them without a name)
# Each film has only the music in it; <id>.csv says which sound was played when, how loud, how fast and what for (Sfx.Diary), and the page plays them on top. Nothing is heard while filming.
# Run it again after changing sounds or when they are played. The films stay out of git (Share/Audio/Review/): they are made in about a minute.
R=$(cd "$(dirname "$0")/../.." && pwd); G=${BLOOM:-$R/Builds/Mac/Bloom.app}/Contents/MacOS/Bloom; O=$R/Share/Audio/Review; W=$(mktemp -d); mkdir -p "$O"
# id | seconds | player (share of blows answered well, too early, careless strokes) | scene
scenes='general|45|.45,.35,.03|-bloommode boss -bloomcleared general
wolf|45|.45,.35,.03|-bloommode boss -bloomcleared wolf
serpent|45|.45,.35,.03|-bloommode boss -bloomcleared serpent
jade|45|.45,.35,.03|-bloommode boss -bloomcleared jade
heron|45|.45,.35,.03|-bloommode boss -bloomcleared heron
peony|45|.45,.35,.03|-bloommode boss -bloomcleared peony
carp|45|.45,.35,.03|-bloommode boss -bloomcleared carp+
lions|45|.45,.35,.03|-bloommode boss -bloomcleared lions++
wave|45|.45,.35,.03|-bloommode boss -bloomcleared wave
bell|45|.45,.35,.03|-bloommode boss -bloomcleared bell
victory|60|1,0,0|-bloommode boss -bloomcleared general++:.03
chapter|60|1,0,0|-bloommode chapter
prologue|75|1,0,0|-bloommode prologue'
film() {
  IFS='|' read -r id s who args <<< "$1"; local d=$W/$id; mkdir -p "$d"
  "$G" -batchmode -logFile "$d/log.txt" -bloomcapture "$d" $args -bloomperson $who -bloomsound yes -bloomevery 2 -bloomwidth 640 -bloomticks $((s * 60 + 60)) </dev/null >/dev/null 2>&1
  if [ ! -s "$d/sounds.csv" ] || grep -q "Exception" "$d/log.txt"; then echo "FAILED $id: $(grep -m1 -A2 Exception "$d/log.txt" | tr '\n' ' ')"; return; fi
  ffmpeg -nostdin -y -loglevel error -framerate 30 -start_number 30 -i "$d/%04d.jpg" -i "$d/music.wav" -c:v libx264 -preset fast -crf 30 -g 30 -pix_fmt yuv420p -threads 2 -c:a aac -b:a 128k -movflags +faststart "$O/$id.mp4" && cp "$d/sounds.csv" "$O/$id.csv" && echo "$id $(wc -l < "$O/$id.csv" | tr -d ' ') sounds, $(du -k "$O/$id.mp4" | cut -f1) KB"; rm -rf "$d"
}
n=0; while IFS= read -r row; do [ $# -gt 0 ] && ! printf '%s\n' "$@" | grep -qx "${row%%|*}" && continue; film "$row" & n=$((n+1)); [ $((n % ${JOBS:-4})) = 0 ] && wait; done <<< "$scenes"; wait; rm -rf "$W"; python3 "$R/Share/Tools/sounds.py"
