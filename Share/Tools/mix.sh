#!/bin/bash
# Makes game sounds out of the user's recordings: ink sounds, Sumi's voice, and the layers of every song that play in step.
# Usage: Share/Tools/mix.sh [effects|music|dawn]   Reads Share/Audio/New, writes Share/Audio. Needs ffmpeg, and Blender for dawn.
cd "$(dirname "$0")/../Audio" || exit 1; N=New/Effects; Q="ffmpeg -y -loglevel error"
SPLAT="$N/Ink_Splat.wav"; SWISH="$N/Ink_Swish.wav"
pitch() { echo "aresample=48000,asetrate=48000*$1,aresample=48000"; }      # higher is also shorter, as with a tape

effects() {
  # a white charge is ready: one drop, there at once and gone before the next stroke lands
  k=1; for p in 1 1.09; do $Q -i $SPLAT -i $SPLAT -filter_complex "[0]$(pitch 2.1*$p),highpass=260,volume=.9[a];[1]$(pitch 3.2*$p),adelay=55|55,volume=.55[b];[a][b]amix=2:duration=longest:normalize=0,afade=t=out:st=0.10:d=0.12,atrim=end=0.22,volume=2dB,alimiter=limit=.8[o]" -map "[o]" -ac 1 charge_$k.wav; k=$((k+1)); done
  # a lesson is done: a seal pressed on paper
  $Q -i $SPLAT -i $SWISH -filter_complex "[0]$(pitch 0.8),lowpass=1500,volume=1.5[a];[1]$(pitch 2.6),highpass=1200,adelay=70|70,volume=.5[b];[a][b]amix=2:duration=longest:normalize=0,afade=t=out:st=0.22:d=0.16,atrim=end=0.38,alimiter=limit=.8[o]" -map "[o]" -ac 1 learned_1.wav
  # the Goddess leaves: the white stroke runs back into the brush
  $Q -i $SWISH -i $SPLAT -filter_complex "[0]$(pitch 0.62),areverse,volume=1.8[a];[1]$(pitch 0.7),adelay=900|900,volume=.7[b];[a][b]amix=2:duration=longest:normalize=0,aecho=.8:.5:90|170:.2|.1,volume=2dB,alimiter=limit=.85[o]" -map "[o]" -ac 1 descend_1.wav
  # small drops sinking into paper, played several times in a row
  k=1; for p in 1.7 2.0 2.35 2.7; do $Q -i $SPLAT -i $SWISH -filter_complex "[0]$(pitch $p),lowpass=6500,volume=.9[a];[1]$(pitch 1.9),adelay=20|20,volume=.45[b];[a][b]amix=2:duration=longest:normalize=0,aecho=.8:.4:45:.15,volume=5dB,alimiter=limit=.8[o]" -map "[o]" -ac 1 heal_$k.wav; k=$((k+1)); done
  # a white stroke: a very wide wet brush, then a bucket of ink
  $Q -i $SWISH -i $SPLAT -i $SPLAT -filter_complex "[0]$(pitch 0.5),volume=2.2[a];[1]$(pitch 0.55),adelay=260|260,volume=1.2[b];[2]$(pitch 0.8),adelay=380|380,volume=.7[c];[a][b][c]amix=3:duration=longest:normalize=0,aecho=.8:.6:90|170:.28|.16,alimiter=limit=.89[o]" -map "[o]" -ac 1 white_1.wav
  k=1; for p in .86 1 1.17 1.34; do $Q -i $SPLAT -af "$(pitch $p)" -ac 1 splat_$k.wav; k=$((k+1)); done
  k=1; for p in .8 1 1.2; do $Q -i $SWISH -af "$(pitch $p),volume=4dB,alimiter=limit=.9" -ac 1 swish_$k.wav; k=$((k+1)); done
  # she is hit: ink on cloth, dull and close, under her voice
  $Q -i $SPLAT -af "$(pitch 0.62),lowpass=2600,volume=3dB,alimiter=limit=.9" -ac 1 hurt_1.wav; $Q -i $SPLAT -af "$(pitch 0.7),lowpass=2300,volume=3dB,alimiter=limit=.9" -ac 1 hurt_2.wav
  k=1; for f in Attack_01 Attack_02; do for p in 1 .955 1.05; do $Q -i $N/Sumi/$f.wav -af "$(pitch $p)" -ac 1 voice_attack_$k.wav; k=$((k+1)); done; done
  k=1; for p in 1 .96 1.05; do $Q -i $N/Sumi/Hit_Light.wav -af "$(pitch $p),volume=2dB,alimiter=limit=.9" -ac 1 voice_hit_$k.wav; k=$((k+1)); done
  cp $N/Sumi/Hit_Heavy.wav voice_hurt_1.wav; $Q -i $N/Sumi/Hit_Heavy.wav -af "$(pitch .95)" -ac 1 voice_hurt_2.wav
  k=1; for p in 1 1.05; do $Q -i $N/Sumi/Jump.wav -af "$(pitch $p),volume=2dB" -ac 1 voice_jump_$k.wav; k=$((k+1)); done
  # her breath while running: the ends are blended so that the loop has no seam
  $Q -i $N/Sumi/Run_Loop.wav -filter_complex "[0]asplit[a][b];[a]atrim=start=0:end=0.12,asetpts=PTS-STARTPTS[h];[b]atrim=start=0.12,asetpts=PTS-STARTPTS[t];[t][h]acrossfade=d=0.12:c1=tri:c2=tri,volume=8dB,alimiter=limit=.9[o]" -map "[o]" -ac 1 voice_run.wav
}

# song <folder> <id>: groups the stems of a song into up to seven layers of equal length, Music/<id>.<layer>.mp3. Played together they are the song as it was written.
# Music.json says which of them sound when, counted in bars.
layer() { local id=$1 name=$2; shift 2; local a=(); for f in "$@"; do [ -f "$f" ] && a+=(-i "$f"); done; [ ${#a[@]} -gt 0 ] || return; $Q "${a[@]}" -filter_complex "amix=inputs=$((${#a[@]}/2)):normalize=0,volume=-1.5dB,alimiter=limit=.97:level=0" -ar 48000 -ac 2 -c:a libmp3lame -q:a 1 "Music/$id.$name.mp3"; }
song() {
  local d; d=$(ls -d New/"$1"*Stems*); local n=(); for x in "Drums|Percussion" "Bass" "Strings|Synth" "Guitar|Keyboard" "Woodwinds" "Brass|Other" "Lead Vocals|Backing Vocals"; do n+=("$x"); done; local names=(drums bass strings pluck winds brass voice)
  for k in 0 1 2 3 4 5 6; do local f=(); while IFS= read -r g; do f+=("$g"); done < <(ls "$d"/*.mp3 | grep -E "/[0-9]+ (${n[$k]})\.mp3$"); layer "$2" "${names[$k]}" "${f[@]}" & done; wait
}
# slow <from> <to> <speed>: the layers of a song again at another speed, at the same pitch. In Music.json divide "first" and "bar" by the speed.
slow() {
  local t; t=$(mktemp -d); for f in Music/$1.*.mp3; do local l=${f#Music/$1.}; l=${l%.mp3}; [ "$l" = voice ] && continue
    ( $Q -i "$f" -ar 48000 -ac 2 "$t/$l.wav" && "${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}" -b --factory-startup -P ../Tools/slow.py -- "$t/$l.wav" "$t/$l.slow.wav" "$3" >/dev/null 2>&1 && $Q -i "$t/$l.slow.wav" -ar 48000 -ac 2 -c:a libmp3lame -q:a 1 "Music/$2.$l.mp3" ) & done; wait; rm -r "$t"
}
dawn() { slow goddess dawn .9; }      # the prologue: the same song, calmer

music() { mkdir -p Music; song "Awakening of the Goddess" goddess; song "Origami Fox" fox; song "Flower Dance" flower; song "Empty Wind" wind; song "The Art of War" general; song "Awakening Universe" serpent; song "Celestial Wolf" wolf; dawn; }

case "$1" in effects) effects;; music) music;; dawn) dawn;; *) effects; music;; esac
