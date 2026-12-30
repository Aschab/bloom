# Balance lab
All thresholds are investigation flags. Protect satisfying outliers and the option of painting almost entirely in one hue. Do not infer human enjoyment from simulated damage.
 
## Damage
Round once to nearest integer, halves up. Base × step × evolution × (1 + general bonuses) × (1 + conditional bonuses) × vulnerability. Gun-free melee has no random criticals in slice. General includes Inspiration and retained-well damage, conditional includes surf, aerial, mono and divine. Example 120 × 1.6 × 1.35 × 1.08 × 1.30 = 363.9168 → 364. Guard multiplier 0.2 unless broken. Use snapshot of final primary before target armour for secondary coefficients then apply each secondary victim's defence once. No proc creates a proc. Cap 32 spawned secondary damage areas per player per tick, stable ID order. Aggregate visuals separately.
 
## Protocol
Create BalanceLab with spawn preset, seed, loadout edit, grant token, automatic reset, camera free/fixed, AI freeze, invulnerability, single step and capture CSV. Same definition snapshots and simulation functions as Valley. Use 30 seeds per comparison, matched tiers and reward count. Warm up 10 s. Report median, p95 and worst seed. Save run configuration, editor and build versions, GPU, CPU and resolution. Reproduce anomalies in a player build. Keep all logs local.
 
| Fixture | Layout | Metric |
|---|---|---|
| Field | 100 ashigaru, grid 10 × 10, spacing 2 m | Clear time, contacts per swing |
| Wall | 40 parasols, 4 lines | Break time and flank benefit |
| Hunt | 20 tengu on 16 m ring | Damage taken, gap close |
| Duel | General in 20 m circle | 15–35 s engagement goal |
| Siege | 300 mixed, 70/15/10/5 percent CSV order | Frame time and offscreen hits |
| Giant | 60 s unarmoured dummy | Single target damage, effective uptime |
| Guardian | Real Wolf, all phases | 3–5 min target, exposure time |
| Flood | 10 replacements per second, cap 500 for 10 min | Memory stability and proc caps |

Run RRR, YYY, BBB, alternating pairs, RYB, aerial/surf and reactive black policies. For bots face closest threat, advance until reach, attack on first legal tick, dodge when predicted hit is 90 ms away for reactive tests. Compare against input delay 180 ms novice. Generate legal branch combinations headlessly first. Recheck suspicious outliers with collisions enabled. Flag a base >20% from comparable median across fixtures, dominant build >50% across most fixtures, evolution inferior on all dimensions or any resource loop. Plot damage, safety, coverage and access to white separately. Validate objectives reachable without RGB. Track optional reward count and actual time to first choice. If kills make no route difference, change positions or objective threats before HP.
 
## Performance
Proposed reference Ryzen 5 3600, GTX 1660 Super, 16 GB, SSD, 1080p medium. Measure Windows standalone. Goal p95 CPU and GPU each ≤16.67 ms after warmup. Target simulation 4 ms, presentation 4 ms, other main thread 4 ms, remaining headroom. No recurring allocations per attack. Reduce distant rig updates, secondary particles and render scale first. Never remove telegraphs. Benchmark 100/300/500 agents individually. Prototype on available machine, record differences. Do not claim target met without capture.
