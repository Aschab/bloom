# Valley of a Thousand Moons  /  greybox brief
![Late field](../Art/Play.png)
World X east, Z north. Build 240 × 200 m around origin. South entrance (0,-88), low unobstructed banks along x ±38. North lake radius 35 centred (0,60). Provide three 12 m approaches to central bridge, two bypasses around each well, one 18 m uninterrupted surf line south to lake. Towers and bamboo fade near camera. Place encounter anchors from Data/Field.json. Show next two required marks on map immediately. Optional subjects appear within 45 m. Return player to last safe anchor if outside boundary for 1 s. Preserve hypothesis of scale until controller runs measure travel.
 
## In the game now
Where this section and the brief below differ, this section is right. The valley is now three maps, one per guardian. Everything about them is in `Assets/BloomGame/Resources/Data/World.json`; `Core/Plan.cs` lays them out.

| | The Banner Pass | The Dry River | The Sleeping Lake |
|---|---|---|---|
| Size | 244 x 224 m | 280 x 252 m | 304 x 276 m |
| Look | warm paper, tents, castle gate | pale mist, water, reeds, bamboo | night, moon, cedars, wide lake |
| To do, two of three | paint war banners (red, yellow, blue) | win and fill inkwells (orange, purple, green) | wake cherry trees (teal, amber, magenta) |
| What shows the way | coloured smoke from their signal fires | dark veins of ink in the ground | petals drifting on the wind |
| Guardian | General: red smoke at the gate | Serpent: mist over the basin | Wolf: a pillar of moonlight |
| Own minions | War Drummer | Kappa, Toad | Shadow Wolf, Lantern Ghost |

- **Every run is laid out anew.** The three quests take three of eight possible places, the hidden things five to seven of ten to twelve. The same seed always gives the same map.
- **No arrows, no distances.** The top of the screen says what to do and what to look for, for nine seconds after it changes; the pause menu repeats it. After about 75 seconds without progress Tabi turns into the lantern and leads the way.
- **Hidden things**, all opened with any stroke: a *jar* holds ink and a colour buff, a *shrine* heals half and gives the ink of all three pigments, a *scroll* holds four times as much ink as a banner, well or tree.
- Three strokes of the right colour are enough for a banner or tree; any other colour works too, only slower. A well is filled the same way once its three waves are beaten, or slowly by standing in the ring. The next wave comes when 3 soldiers are left.
- Banners and trees heal 8%, wells 30%. The third one is optional and helps in the fight that follows: the General arrives without his helmet, and Sumi meets the Wolf with the ink of all three pigments at work.
- Camps are asleep until she comes near, and only those around her exist. That keeps a big map as cheap as a small one.
- Every cleared place saves the run. After a defeat the player may try again from the last one. Ink and everything bought stay.

**Enemies.** Everywhere: Ashigaru and *Ink Blots*, small drops that jump at her and die from one stroke. Numbers are in `Enemies.csv`.
- *War Drummer* (pass): hurts nobody, but his beat makes everyone around him faster. Beat him first.
- **Rivers part every map.** Roads meet them at broken bridges, and only the brush carries her over (`Combat.md`). They run: streaks, crests, foam and petals drift the way the river goes. Whoever stands at a bank and cannot go on is told how to cross, until she has done it twice.
- *Kappa* (river, swims): curls up and rolls in a long line, then sits dizzy.
- *Toad* (river): big and heavy, leaps on the place where she stands. The ring shows where it lands.
- *Shadow Wolf* (lake): circles quickly and pounces from the side.
- *Lantern Ghost* (lake): floats close and bursts. Beaten in time, it does not.
- The Parasol belongs to the pass, the Tengu to the pass, the Oni to the lake.

## Not a tutorial any more
The user's decision: the prologue teaches everything, so the General, the Serpent and the Wolf can come in any order and later be drawn with the others. What only these maps have (banners, wells, trees, rivers, hidden things) Tabi still explains when it is first met. What each of the three demands most has stayed: the General counters, the Serpent jumps and strokes in the air, the Wolf phrases of three colours.

## Objective state machine
Hidden → available → engaged → resolved → claimed. Entry inside radius starts. Leaving suspends local progress and resets active enemy positions after 20 s without damage. Never reset completed waves or issue duplicate rewards. Once a well is claimed, adjacent forces may threaten it but never revoke it.
 
1. **Arrival, 0–2 min.** A short wave of 30 teaches the red sweep. First dodge prompt before an isolated thrust. The first marked officer at bridge introduces black, grants a regular choice. Skipping him leaves the bridge guarded.
2. **Choose two wells, 2–9 min.** All three are live. Inside the ring defeat three distinct defending formations. Wave one has 36 soldiers in three files, wave two 24 soldiers and 8 shields, wave three 20 soldiers, 6 archers and 2 oni. Next wave when ≤3 remain. Each well ends when all marked defenders are resolved, then stand inside for 4 cumulative seconds. Stop reinforcements, grant choice, apply wash. West adds cedars, east adds reef, south lilies. Keep minor motifs independent of required colour.
3. **Optional diversions, 1–4 min.** Shrine asks for three distinct successful action types from aerial, surf, counter, finisher and mixture against a respawning file of 12. Grove asks player to intercept three groups of 10 before they reach a crane nest 40 m away. Three leaks disperse birds, still paint feathers. No repeat rewards.
4. **Serpent, 9–13 min.** First well wakes the river. Lure head across banks. Required in addition to two wells. Its river becomes traversable with no new collision walls.
5. **Last light, 13–16 min.** Completing both requirements gives a choice to explore or enter lake. On confirmation save pre-boss snapshot, settle outstanding rewards first. Dissolve distant actors. Summon Wolf. Never seal someone into the fight automatically.
6. **Guardian and reveal, 16–22 min.** Win commits painting and unlocks gallery. Defeat at any time ends run after archive. Time bands are playtest goals. Never stall fast players.
 
## Director
Recompute every second of unpaused simulation. Start stage 0. First well, second well and Serpent each add one stage regardless of order. Stage 4 starts only on entering lake. Target field populations 80/140/220/300, simultaneous attack tokens 2/3/4/6. Each 90 s active field time adds 5% population, max 20%, clamp to quality budget. No increase in gallery, menus, exploration without threats or cutscenes. Fodder HP ×(1+0.12 stage), incoming damage ×(1+0.09 stage) on spawn, fixed boss stats. No retroactive healing. No passive endless growth.
 
Each open well sends one file of 12 from 35+ m every 45 s towards closest contested zone if capacity permits. Use reserved capacity for objective spawns, delay others. When cap reached recycle distant unengaged agents first. A marked defender cannot be recycled. If stuck for 5 s repath, after 10 s reposition to a valid visible marked entrance. After each victory offer 12 s reprieve from new assaults. High Inspiration can invite a visible optional formation at the edge. Never add attack tokens for skilled play.
 
## Agent rules
Seek formation slot → wait facing player → reserve token → telegraph → strike → recover → release. Release immediately on stagger, loss of target or despawn. Round robin favour visible close threats. At most one offscreen attacker with 1.2 s directional warning. No behind-camera instant damage. CSV defines base stats. Hit once per strike. 
- Ashigaru advance shoulder to shoulder. Straight 1.2 m wide stab, sidestep on recovery.
- Parasol is a one-eyed umbrella spirit that floats, stares and dives. It blocks 80% in frontal 120° until poise breaks. Lift rim before bash. Flank or use black.
- Tengu backpedal to 12 m. Ground marker fixed 0.4 s before arrow. Land within melee reach for recovery.
- Oni raises club for 4 m circular impact. Immune to displacement, vulnerable after miss.
- General opens fan to direct a line charge, then advances through a 120° slash. Alternate every recovery. At half HP flank with two six-person files once. Defeat restores the bridge and grants a brush modifier. No tactics block a single-colour clear.
