# Valley of a Thousand Moons  /  greybox brief
![Late field](../Art/Play.png)
World X east, Z north. Build 240 × 200 m around origin. South entrance (0,-88), low unobstructed banks along x ±38. North lake radius 35 centred (0,60). Provide three 12 m approaches to central bridge, two bypasses around each well, one 18 m uninterrupted surf line south to lake. Towers and bamboo fade near camera. Place encounter anchors from Data/Field.json. Show next two required marks on map immediately. Optional subjects appear within 45 m. Return player to last safe anchor if outside boundary for 1 s. Preserve hypothesis of scale until controller runs measure travel.
 
## In the game now
Where this section and the brief below differ, this section is right. Layout, waves and population live in `Assets/BloomGame/Resources/Data/Valley.json`.
- Order: arrival at the south, **two of three war banners**, General at the bridge, **two of three wells**, Serpent at the river as soon as one well is restored, **two of three sleeping cherry trees**, Wolf at the lake.
- These small tasks teach the colours the next fight uses. Banners are red, yellow and blue. Wells are orange (west), purple (east) and green (south). Trees are teal, amber and magenta.
- **Banners** and **trees** are painted while their guards fight back. Three strokes of the right colour are enough; any other colour works too, only slower. A **well** is filled the same way once its waves are beaten, or slowly by standing in the ring.
- Banners and trees heal 8% and give 30 ink, wells heal 30%. The third banner and the third tree are optional and help in the fight that follows: the General arrives without his helmet, and Sumi meets the Wolf with one more white charge.
- A well has five waves. The next wave comes when 3 soldiers are left, and the last one also ends at 3.
- Every cleared place gives one choice of three cards and saves the run. After a defeat the player may try again from the last cleared place, with cards and strokes kept. This is on purpose more lenient than the brief.
- Roofs, trees and gates open up when they hide Sumi. Plants bow around her.
- Not built yet: shrine, grove, idle reinforcement files from open wells, "explore or enter" choice before the lake.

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
