# Design decisions  |  2026-12-28
## Owner direction
- Solo developer, ambitious production. Clean Unity project. The implementing AI evaluates supplied purchases. PC/Steam, controller first. English for code, documentation and initial player text. Localizable from day one. No voices.
- Traditional manually pressed musou attacks. Always three primaries. Ordered mixtures and branching evolutions. Black rewards defence. Dynamic camera, Ink Surfing and contextual air attacks. No beat checks.
- Objectives award upgrades. Variation earns bonuses. Repetition never reduces base effectiveness. Living battlefield with escalating pressure.
- A 15–25 minute chapter produces an individual painting and shareable timelapse. Chapters form a continuous scroll. Prioritise combat. Interpret actions in a separate structured composition. Location and finishing pigment shape major subjects.
- Girl and Goddess are the same creator. She chose forgetting for the joy of creation. No evil force. Ordinary inhabitants sense familiarity, then remember after run one. Japanese folklore anchors a wider mythology. Mystical, elegant, psychedelic brushwork.
- Specify the full game at design level and the first chapter at implementation depth.

## Working calls, reversible after playtests
Voice overlays mean written lines over action, optional brush and instrument cues, no vocal samples. A run ends on victory, defeat or explicit retirement after play. Three chapters, seven settings, a separate epilogue. Windows x64, offline, Unity 6 LTS URP. Tune numbers in Data. Use LB as an alternate white modifier, preserving hold by default. Transformation has priority over the earlier Sumi concept. Its seal is the ultimate. No competing ultimate input. A boss always resolves into its defining subject. Optional artistic details vary. One required miniboss in the slice.
 
Difficulty rises mainly through world events. Rank changes never alter recovery frames or guaranteed rewards. Optional events decorate the painting even when missed. Protect the actual first painting for the ending. Archive the final still alongside event data in case a renderer changes.

## After the first playtest of the slice, 2026-12-28
- Owner: the slice is fun, so production goes all in. Asked for more juice, readable attacks, a directional counter with heavy stagger, and soldiers that float and burst into creatures of their colour. The scroll follows position, time and actions.
- Owner makes 3D models with Tripo, more paintings, and all music and sounds. Claude cuts, rigs, animates and integrates them.
- Working calls: a counter aims back at the attacker unless the stick points elsewhere. Dodge hints are on by default. The Umbrella enemy becomes the floating spirit of the concept art when its model arrives.

## After the second playtest, 2026-12-28
- Owner: difficulty is right, it took three tries. White kills heal a little. A moment of protection after each hit, and it must be visible. The scroll is painted from left to right in the order things happened, with different pictures for winning and dying. Models come from Tripo through Blender until its credits end.
- Working calls: a chapter's scroll grows with progress, so dying early leaves bare paper. The Goddess stands where she appeared and the girl still closes the scroll.

## After the fourth playtest, 2026-12-30 (night)
- Owner: more cinematic and narrative, starting with a playable prologue. Lessons never during a boss, only hints that do not stop the fight. Adaptive music from stems in the prologue and every chapter. Ink flies to the brush as strokes. No upgrades during a run, only the wheel. More combos and air combos bought with ink, variations to choose for each colour. More action game than musou.
- Working calls: one style and one ink in use per primary, switching is free. The third stroke mixes after the General, because the prologue already teaches the first mixture. The Serpent gives the first air combo. Holding a button no longer spends white. Ink spent on the removed "memory" upgrade was paid back. The General, scrolls and trees give ink where they gave cards.

## After playing the prologue, 2026-12-31
- Owner: a way to play the prologue again. Sumi's feet stood crooked. The prologue should be only the clearing and three paths, longer than before, so that nobody gets lost. Scenes first show her and the thing the ink comes from, then start; gathering the ink takes longer.
- Working calls: each path ends in its place and a shorter way home opens there once the pigment is practised, so long paths are never walked back. The trail she came on closes behind her.

## After playing the prologue again, 2026-12-31 (evening)
- Owner: took all three colours, came back to the middle and nothing happened. Steps in the dark should sound like steps on water. Running without the brush looked wrong, running with it is right. Try the music a tenth slower; if that does not sound good there will be new music.
- The cause: each colour also had a task, the game never made that clear, and it let her leave. Working calls: a place closes until its task is done, the task is shown and counted, and a save with several unused colours goes straight on to the deer.

## Look, last stroke and direction, 2026-12-31 (night)
- Owner: three fonts, and an interface after `Share/Art/BetterUx.png`. The last stroke offers three choices, one on each attack button: the colour used most, its complement, and one that depends on other things and is always different, each with its own pose and staging. A scroll with chapters after the prologue. Direction for later: every chapter has three guardians, drawn at random from a large selection along a path the player chooses; the last chapter brings back beaten guardians two at a time.
- Working calls: what is playable now (General, Serpent, Wolf) is one chapter on that scroll, the Valley. The world stands still while the player chooses, with no time limit, and the button that was being hammered does not count. Red always holds the most used colour, blue its complement, yellow the third. What was offered lately comes back less. The choice is remembered in the profile and colours the chapter scroll. Paths that are not built yet are shown as white paper. The prologue is played again from the scroll, so its row left the title menu.

## Koto, rivers and the order of colour, 2026-12-31 (late night)
- Owner: the lights that lead to the colours start in the middle. Many more red leaves and fireflies, around Sumi. Koto chords for a colour, a koto arpeggio for a beaten guardian and for the last stroke; the old bell voice is gone for good. Colour runs out from Sumi once the small task is done, and lights the lanterns. The river is blue and flows from the start. The brush forgets its colours after 0.7 s. Rivers flow everywhere and can only be crossed on the brush.
- Working calls: what holds a pigment (river, fireflies, great maple) has its colour from the start; her clothes and strokes have it when she takes it, the land when she has used it. A colour that needs two pigments shows the one that is there. Bridges in the Valley are broken, otherwise the rule would mean nothing there; the prologue keeps one whole bridge on the way home. Falling in costs no life. Soldiers cannot cross either, except the three that swim or fly, and whoever is thrown in is beaten. The white chain shares the 0.7 s. The held breath now sits between 0.34 and 0.7 s, which is narrow.

## Corruption, 2026-12-31 (last round)
- Owner: guardians should look corrupted and monstrous, with black goo, one general system for all of them, less and less the more they are painted; how they looked until now is how they end up. They take the colour away where they move and attack. The same for mini bosses and big enemies. The lights of the prologue slowly appear after "Something is missing."
- Working calls: the ooze follows the health that is left and only ever gets less. It is only a look and changes no rule. Yellow eyes in it were not asked for. Drained land stays grey until it is painted. Oni and Toad count as big enemies, ordinary soldiers stay clean so that the big ones stand out.

## Shapes, washes and a ramp, 2026-12-31 (New Year's Eve)
- Owner: only names while the scroll is painted, no times. The deer runs at her until one counter works, wounds are healed and Tabi says that he helps. A short taiko for notes about what she did, two strokes for new bests. No white button any more: the end of a phrase is white when there is a charge. The Goddess fills on her own with five or more buffs, empties without them, must take skill, and is introduced in the next chapter. Thirty unique guardians. Difficulties that add mechanics. The wheel was far too cheap; later things should cost more and may need a guardian beaten first. Guardians change shape as paint, like Tabi; the Wolf becomes the moon and cannot be hurt for a while.
- Working calls: a shape can be worn out by dodging well, so skill shortens it and nobody waits. Shapes come only every second round, otherwise the fights were mostly waiting. Difficulties are called washes, the second opens by finishing the valley, and a darker one leaves more ink. Every purchase makes the next 3% dearer. The ring of the Goddess takes 20 seconds, empties in 7 and loses a quarter with every wound (the wound was not asked for): at 8 seconds an automated player who pressed at random got her every 26 to 60 seconds. Things already bought stay bought.
- The camera now stays inside the clearings of the prologue; it used to end up behind the trees in the fight with the deer.
