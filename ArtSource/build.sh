#!/bin/bash
# Rebuilds every model and animation. Usage: ArtSource/build.sh [preview folder]
cd "$(dirname "$0")"; P=${1:+--preview $1}; L=$(mktemp -d)
bl() { n=$1; shift; /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P "$@" $P > "$L/$n.log" 2>&1 & }
bl girl girl.py --
for k in Ashigaru Parasol Tengu Oni General; do bl $k soldiers.py -- --kind $k; done
for k in Serpent Wolf; do bl $k bosses.py -- --kind $k; done
for k in Blot Drummer Kappa Toad ShadowWolf Chochin; do bl $k minions.py -- --kind $k; done
bl props props.py --
bl deer deer.py --
for k in Crane Fox Tree Koi Lantern Butterfly Lotus Dragon; do bl tabi$k tabi.py -- $k; done
bl textures textures.py --
wait; grep -hE 'EXPORTED|TEXTURES|Error|Traceback|line [0-9]+, in' "$L"/*.log
