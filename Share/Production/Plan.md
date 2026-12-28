# Implementation backlog
Relative paths below start at Assets/Bloom. Each row is an independent change with a failing test, implementation and passing gate. Use Tests/EditMode/[type]Tests.cs for rules, Tests/PlayMode/[type]Tests.cs for scene interactions. Associate captures and profiler traces with milestone and seed. Never skip a red test to reach the next row. No game code is included in this design package.

| Step | Needs | Create or modify | First test and completion gate |
|---|---|---|---|
| M00a | Clean editor | Core/Ids.cs, Editor/ContentImporter.cs, Content/Definitions.cs | Reject duplicate keys and broken evolution edges. Import Data with stable IDs and reimport without drift. |
| M00b | 00a | Presentation/Bootstrap.cs, Input.inputactions, Presentation/TextBank.cs | Boot offline with gamepad. Rebind action, resolve glyph and missing-locale fallback. |
| M01a | 00b | Simulation/Motor.cs, Presentation/PlayerRoot.prefab | Reproduce travel, air reset, collision and dodge windows from Combat. |
| M01b | 01a | Presentation/CameraRig.cs, Simulation/Surf.cs | Verify camera hysteresis and surf jump exit in a grey corridor. |
| M02 | 01a | Simulation/Strike.cs, Simulation/Contacts.cs | One press produces one sweep and one hit per victim. Test cancellation on each segment and three chains against 30 dummies. |
| M03a | 02 | Simulation/Pigment.cs, Simulation/Harmony.cs | Six pairs plus independent expiry and non-overlap charge tests. |
| M03b | 03a | Simulation/Special.cs, Presentation/InkFeedback.cs | Verify white input alternatives, black precedence, charge spend and pause. |
| M04 | 02 | Simulation/Crowd.cs, Presentation/AgentPool.cs | Validate tokens and recovery on despawn. Profile 100, 300 and 500. |
| M05 | 03b,04 | Editor/BalanceLab.cs, Simulation/Scenario.cs | Repeat three seeded fixtures. Export comparable CSV and check proc limits. |
| M06a | 00a | Artwork/EventLog.cs, Artwork/Layout.cs | Synthetic one-colour and mixed recordings resolve stable commands, including sparse data. Begin alongside M01. |
| M06b | 06a | Artwork/Composer.cs, Artwork/Brush.shader | Reproduce Valley targets using masks, single moon and river. Test 2-panel seam. |
| M06c | 06a | Persistence/VideoWriter.cs | Encode 2 s test, cancel safely, verify decoded frame count on Windows. Establish codec availability early. |
| M07 | 01b,06b | Presentation/Ink.shader, Presentation/Trail.cs | Test texture shimmer, crowd legibility and reduced effects on one lane. |
| M08 | 03b,05 | Simulation/Build.cs, Simulation/Offers.cs, Presentation/ChoicePanel.cs | Validate every path, bank and replace with no duplicated reward. |
| M09 | 04,08 | Simulation/Director.cs, Simulation/Objective.cs, Presentation/Valley.unity | Complete both orders of Serpent and second well. Test all well pairs. |
| M10 | 03b,07 | Simulation/Divinity.cs, Presentation/FormView.cs | Transform on chord. Spend once, preserve techniques, seal once and record. |
| M11 | 06b,09 | Simulation/Serpent.cs, Presentation/RiverView.cs | Lure on opposite banks, resolve two different rivers and a valid short-path fallback. |
| M12 | 10,11 | Simulation/Wolf.cs, Presentation/LakeRig.cs | All thresholds, openings, accessibility and positional tests. |
| M13a | 06c,12 | Persistence/Archive.cs, Presentation/Gallery.cs | Save on defeat and win. Cold load, export PNG and MP4, retry after disk error. |
| M13b | 13a | Persistence/Profile.cs, Presentation/Workshop.unity | Run one terminal event unlocks recognition. Check resume and preserved first work. |
| M14 | All | Presentation/Valley.unity, Tests/PlayMode/ChapterTests.cs | Complete 15–25 minute gamepad run, player review, archive and export. |
| M15 | Slice review | Simulation/Route.cs, Artwork/Scroll.cs | Produce second landscape, then three-chapter journey. Validate transitions before scaling roster. |

## Running tests
From project root with editor closed set UNITY to editor executable. Run once per platform, replace EditMode with PlayMode for scenes.
```powershell
& $env:UNITY -batchmode -nographics -projectPath $PWD.Path -runTests -testPlatform EditMode -testResults "$($PWD.Path)/EditMode.xml" -logFile "$($PWD.Path)/EditMode.log"
```
For rendering and video remove -nographics and use a graphics-capable runner. Check XML and log for actual tests, failures and exceptions. Run standalone Steam controller smoke test separately. Defer commerce, achievements and extra chapters until slice gate.
