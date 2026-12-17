# Synaptrace | The Severed City

**Project and task handoff · 17 December 2026 · Windows preview 1.2.0-preview.1**

The approved pixel world runs in Unity. The next design decision is how the player should move, aim and fight. The dissertation still needs a stable study build, a manual pilot and participant evidence.

[Start here](#01--where-we-stand) · [Play and recover](#02--checkout-and-launch) · [Character brief](#07--decisions-for-the-next-design) · [Research](#08--adaptive-difficulty) · [Evidence](#11--what-the-tests-establish) · [Next task](#14--work-order-and-brief) · [Files and hashes](#15--artifact-register)

## 01 / Where we stand

**The playable baseline is ready for comparison.** Commit `8478a7a` on `feature/pixel-world` is the reference for the next character and combat iteration. The Windows player loads the connected campaign. The current operators still use their 1.1 joint rigs.

### Decisions already made

- Gideon approved the pixel-art direction after reviewing the Transit Hub concept. The goal is readable animation at a modest resolution, with distinct moods for exploration, danger, rest and the boss encounter.
- The scope grew from one concept to artwork for all five existing districts, four enemy types, the Signal Warden and six checkpoint camps. The campaign, save identifiers and research systems carry forward.
- Creative Direction 2.0 establishes one adult engineered shapeshifter with a human disguise and a natural predator form. The [Counterpart study](../assets-external/biological-identity/index.html) explores her appearance and motion separately from Unity. Combat, controls and the future of the operator classes remain open.

### Status at handover

| Area | What exists now | What still needs a decision or test |
| --- | --- | --- |
| Source | The recovered 1.1 game and pixel changes are on the remote feature branch. | Decide when to merge. The default branch is older. |
| World | Layered scenery, deck tiles, enemies, boss, camps and a quieter HUD run in Unity. | Check navigation, readability and menus during real play. |
| Player | Three classes, procedural animation, working combat, wall jumps, phase and variable jump height. | Settle the new silhouette, animation, movement and weapon rules together. |
| Research | Three conditions, a pretrained Q-table, telemetry, developer exports and a session extractor. | Fix the trial protocol and measures. Test the final mechanics before collecting results. |
| Distribution | Local Windows release and review builds, an isolated shortcut and a verified ZIP. | The archive is a development preview. No public release or human study is claimed. |

### How to use this handoff

For a quick play session, use section 02. For implementation, read sections 03-07 and 12. For study preparation, read sections 08-11. Section 13 is the manual test sheet. Section 14 is a brief for the next session. Use the linked source and test records when older prototype plans differ from the current game.

## 02 / Checkout and launch

### Recover the right project

The game repository is [Gosentieth/Synaptrace-Dissertation](https://github.com/Gosentieth/Synaptrace-Dissertation/tree/feature/pixel-world). The working checkout on Gideon's machine is `$HOME\VSCodeProjects\Synaptrace-Dissertation`. Open `game/Synaptrace` in Unity **6000.3.10f1**. The first enabled scene is `Assets/Scenes/OpenWorld.unity`. The separate `game/Synaptrace2.0` project and legacy Main and RuinedTransitHub scenes are older work.

```powershell
Set-Location "$HOME\VSCodeProjects\Synaptrace-Dissertation"
git status --short --branch
git log -4 --oneline
git lfs status
```

On a fresh machine, install Git LFS, clone the feature branch and run `git lfs pull` from the root. If PNGs open as small text pointers, resolve LFS before importing. Inspect local edits before switching branches. The OneDrive Documents folder named Synaptrace is a separate concept workspace.

| Commit | What it contributes |
| --- | --- |
| [f81a24c](https://github.com/Gosentieth/Synaptrace-Dissertation/commit/f81a24c) | Recovered playable 1.1 source, operators, tools, tests and adaptive difficulty from the stashed work. |
| [10cb42f](https://github.com/Gosentieth/Synaptrace-Dissertation/commit/10cb42f) | Integrated the district art, enemies, camps, Warden, jump release, HUD changes and pilot metadata. |
| [8478a7a](https://github.com/Gosentieth/Synaptrace-Dissertation/commit/8478a7a) | Fixed train and camp placement, added direct camera capture and recorded final preview validation. |

The two recovery stashes (`d9c650e` and `8637ada`) were retained locally. Their stash numbers can change. The recovered source is committed, so reapplying either stash would risk duplicate changes. The old Synaptrace2.0 branch was at `727a4ef`. Remote `main` was at `cdd4e14` when checked.

The original demo is `$HOME\OneDrive\Documents\Synaptrace\concepts\transit-hub.html`. The neighbouring idle and run images are earlier candidate assets. Use the repository study in section 04 for the expanded art direction.

### Play without touching the 1.1 journey

Use `Builds/Play Pixel Preview.lnk` on the original machine. It targets the release executable with a separate data directory. The equivalent command from the repository root is below.

```powershell
.\Builds\Synaptrace\Synaptrace.exe -synaptrace-data "$env:LOCALAPPDATA\Synaptrace\PixelPreview"
```

Press Enter to begin or continue. A direct launch without the flag shares the normal 1.1 save location. The shortcut reuses its preview folder across launches. Use a different fresh folder per trial. PlayerPrefs can carry class and mode across folders.

## 03 / Campaign and checkpoints

**One continuous 400-unit route connects five districts.** Each district is 80 units wide. Restore the first four relays, defeat the Warden, then use the eastern terminal to transmit. The five memories add story and exploration. They are optional.

| District and x range | Camp and objective | What distinguishes the route |
| --- | --- | --- |
| Transit Hub, 0-80 | Camp 6, relay 44 | Sunset station, passing train, narrow stairs and a Skitter guarding the relay. |
| Wreckage Basin, 80-160 | Camp 86, relay 124 | Orange crane decks, industrial cargo and Brutes on the viaduct and in the archive. |
| Sunken District, 160-240 | Camp 166, relay 204 | Moonlit aqueducts, short stepping platforms and a hovering Signal Orb on the avenue. |
| Neural Facility, 240-320 | Camp 246, relay 284 | Violet crystal, racks, long server balconies and a Sentinel at the uplink. |
| Signal Spire, 320-400 | Camps 326 and 380, terminal 397 | Eclipse, Sentinel and Brute approach, elevated arena, two cover decks and the Warden. |

### What to look for on a playthrough

The first four relays sit at y = 9.75. The matching lower memories sit at y = -5.25. Enter the underpass and use a recovery lift to regain the street. The Spire memory is at (350, 6.75). Approach a terminal and press **E**. The arena checkpoint is `spire-arena` at (380, 8.75). The final transmission terminal is at (397, 8.75).

The Warden has 1,100 HP. Its three stages are Sentinel, Fracture and Last Signal. The aimed volley grows from one to three to five pulses. Low sweeps join later. The encounter requires the four relays. Leaving the arena or dying resets an unfinished fight. Test victory and the final interaction separately.

### What persists

Walking within 1.35 units of a different camp activates it, refills the operator and saves. **M** offers travel to discovered district camps. **J** opens the journal. **F5** returns to the checkpoint. A conduit returns to Transit Hub. The extra arena save is separate from the five district destinations.

[OpenWorldProgression](../game/Synaptrace/Assets/Scripts/World/OpenWorldProgression.cs) tracks progress. [JourneySaveStore](../game/Synaptrace/Assets/Scripts/World/JourneySaveStore.cs) writes `journey-v1.json` with an atomic backup. Continue restores progression and the checkpoint. Ordinary guards and spent caches repopulate on relaunch. Test fallback only on copies of saves.

## 04 / Pixel world production

### Two experiences share the artwork

The [interactive study](../assets-external/pixel-world/index.html) is an offline canvas demo with a placeholder runner, scene selection, speed, pause and zoom controls. Use it to judge palettes and staging. It has no campaign damage or persistent progression. The lakeside camp is a standalone study. In Unity each camp keeps its host district's sky.

The Unity campaign builds the route at runtime. [OpenWorldBootstrapper](../game/Synaptrace/Assets/Scripts/World/OpenWorldBootstrapper.cs) creates tilemaps, platforms, recovery pads, hazards, actors and encounters. [OpenWorldRegion](../game/Synaptrace/Assets/Scripts/World/OpenWorldRegion.cs) supplies stable coordinates and IDs. [OpenWorldAtmosphere](../game/Synaptrace/Assets/Scripts/World/OpenWorldAtmosphere.cs) layers camera-relative scenery with parallax and district fades. The collision route stays independent of the sky.

### Art contract and export

| Asset | Layout and use |
| --- | --- |
| Five vistas and five frames | 560 × 270 each. The 480 × 270 reference composition has 40 extra pixels at each side for scrolling. Unity renders a resizable window. |
| Deck and train | Six 16 × 16 deck tiles, each half a world unit. One 200 × 152 train texture containing four carriages. |
| Guards | Skitter, Signal Orb, Sentinel and Brute each use eight 64 × 64 frames. Enemy logic still chooses attack and movement states. |
| Boss and camp | Four 112 × 88 Warden frames and four 132 × 84 camp frames. The active camp animates the stove and beacon. |

Edit [city.js](../assets-external/pixel-world/city.js) and run the commands below at the repository root. The [exporter](../assets-external/pixel-world/export.cjs) uses the locked canvas dependency, checks 18 textures for names, dimensions and alpha, checks all four train carriages, then writes the Unity PNGs and `Builds/PixelWorld.html`. Node is only needed to regenerate the art.

```powershell
npm.cmd ci --prefix assets-external/pixel-world
npm.cmd run build --prefix assets-external/pixel-world
git diff --stat -- assets-external game/Synaptrace/Assets/Resources/Synaptrace/Pixel/City
```

The [importer](../game/Synaptrace/Assets/Scripts/Editor/PixelArtImportProcessor.cs) preserves pixel dimensions, point filtering and uncompressed city textures without mipmaps. Keep PNGs, metadata and the generator consistent. The four-car train was recentered and aligned to the skyline's top edge. The arena tent faces inward at full scale, with the save trigger unchanged.

Check [WorldInteractable](../game/Synaptrace/Assets/Scripts/World/WorldInteractable.cs) for camp placement, [RushEnemyController](../game/Synaptrace/Assets/Scripts/Enemies/RushEnemyController.cs) for guard frames and [SignalWarden](../game/Synaptrace/Assets/Scripts/World/SignalWarden.cs) for boss timing. The [HUD](../game/Synaptrace/Assets/Scripts/UI/PrototypeHUD.cs) dropped the large timed district title. [Developer tools](../game/Synaptrace/Assets/Scripts/UI/DeveloperToolsHUD.cs) retain the optional diagnostics overlay.

## 05 / Character and movement today

**The world has entered the pixel-art phase. The playable character still uses a procedural joint rig.** The earlier pixel pass added jump-height control. The subsequent licensing, scenery and Windows validation pass left the movement and weapon code unchanged.

### Follow the live player path

Start in `OpenWorldBootstrapper.CreatePlayer`. It builds a Rigidbody2D and collider, then installs [PlayerController](../game/Synaptrace/Assets/Scripts/Player/PlayerController.cs), the loadout, [OperatorRig](../game/Synaptrace/Assets/Scripts/Player/OperatorRig.cs), the weapon controller, developer tools and phase trail. Editing a legacy animation clip alone will leave the campaign rig in place.

The rig blends movement, breathing, airborne tuck, landing compression and phase lean. Its upper body positions the weapon mount, requests an updated weapon pose, then solves the arms to the support and trigger hands. A replacement needs an explicit way to keep feet planted and hands aligned throughout the aim arc, recoil and reload.

### Current tuning for comparison

| Behaviour | Baseline in the campaign | What can break |
| --- | --- | --- |
| Body | 0.78 × 1.18 collider, gravity scale 3.2, continuous collision detection, interpolation and fixed rotation. | Changing the sprite's apparent height can obscure the real landing edge. Keep the foot anchor visible. |
| Run and brake | A/D or arrows. Ground acceleration 78, braking 100, air acceleration 52 in world units per second squared. | Reversing direction on the narrow stairs can feel slippery or abrupt. |
| Jump | Space, W or up arrow. Launch speed 13, coyote time 0.12 s, buffer 0.14 s and fall limit 18. | Early release caps upward speed at 56% of the launch speed. This is a velocity cap, not a height percentage. |
| Walls and lifts | Wall slide 1.8, wall impulse (8.5, 11.5), control lock 0.16 s. Recovery pads use launch speed 20. | Release should shorten a player jump while preserving a stronger lift launch. Check release on the exact lift frame. |
| Phase | Shift, speed 15 for 0.22 s. Cooldown varies by operator. | Ordinary attacks and boss pulses can be phased. Corruption still hurts and the void still resets the player. |

### Compare on the same route

Record the operator, frame rate and input device. Try a standing hop, a running full jump, a late takeoff, a buffered landing jump, a wall reversal and a phase while firing. Repeat on a lift and both Warden cover decks. Check physics at normal speed before judging individual poses in slow motion.

## 06 / Weapons, classes and damage

[OperatorClass.cs](../game/Synaptrace/Assets/Scripts/Player/OperatorClass.cs) defines the live class values and weapon instances. [WeaponCatalog.cs](../game/Synaptrace/Assets/Scripts/Combat/WeaponCatalog.cs) defines the shared specification and older Core weapon. Changing only the Core defaults will miss the three campaign loadouts.

| Operator | Movement and defence | Weapon and ability |
| --- | --- | --- |
| Vanguard | 150 HP, damage ×0.80, speed 9, phase cooldown 0.70 s | Breach cannon. Six pellets, 12 rounds, 1.35 s reload. Bulwark reduces incoming damage by a further 70% for 3 s. Cooldown 12 s. |
| Strider | 110 HP, damage ×1.00, speed 10.5, phase cooldown 0.45 s | Pulse carbine. One shot per primary discharge, 24 rounds, 1.05 s reload. Overdrive multiplies the firing interval by 0.60 for 4 s. Cooldown 10 s. |
| Engineer | 125 HP, damage ×0.95, speed 9.5, phase cooldown 0.60 s | Arc rifle. Two pellets, 18 rounds, 1.15 s reload. Field Repair restores 50 HP when hurt. Cooldown 14 s. |

### How a shot reaches the world

[PlayerWeaponController](../game/Synaptrace/Assets/Scripts/Combat/PlayerWeaponController.cs) reads mouse aim. Hold left for primary fire. Right press begins charging. Releasing before the class threshold fires a normal shot. Holding longer produces a penetrating bolt. R reloads, and Q invokes the operator ability. The campaign path uses raycasts. Visible tracers illustrate the resolved hit.

| Weapon | Primary damage, interval | Charge threshold to full | Bolt damage, cost and penetration |
| --- | --- | --- | --- |
| Breach cannon | 6 × 12, 0.28 s | 0.35 to 1.05 s | 85-170, 3 rounds, 3 targets |
| Pulse carbine | 1 × 32, 0.14 s | 0.30 to 0.80 s | 65-125, 2 rounds, 2 targets |
| Arc rifle | 2 × 23, 0.23 s | 0.32 to 0.95 s | 85-150, 2 rounds, 5 targets |

The mount is found under `Visual Root - Protagonist/Weapon Grip Mount`. The ray origin uses a 0.58-unit forward offset from the mount. If the new gun has a longer barrel or uses a different pivot, compare its muzzle flash, tracer and wall hit at steep angles and when facing left.

### Health and switching

[PlayerVitality](../game/Synaptrace/Assets/Scripts/Player/PlayerVitality.cs) protects against repeated damage for 0.85 s. Regeneration starts after six damage-free seconds at 8 HP/s. Switch from the title or near the active checkpoint. Switching preserves the health fraction, refills the replacement weapon, caps remaining ability cooldown and marks the session as changed.

## 07 / Decisions for the next design

**Character direction received.** The [art handoff](../assets-external/biological-identity/README.md) records the revised straight hair, shared athletic build and industrial clothing, with matching front, profile and motion references. Counterpart is the working title of the study. The 44-pixel size and animation timings are proposals for review.

Her mouth and articulated tail are the intended natural weapons. The brief leaves targeting, inputs, combat timing, acquired forms and progression open. Preserve the working operators, campaign, saves and experiment baseline while reviewing the study. The staged district comparisons provide visual evidence only.

### Decisions to extract from the brief

| Decision | Why it matters | Smallest useful proof |
| --- | --- | --- |
| Identity and silhouette | Character height, armour, hair, clothing and palette affect visibility against bright skies and dark foregrounds. | One neutral pose, a run contact pose and an airborne pose against Transit Hub and Neural Facility at play scale. |
| Facing and aim | Free mouse aim, directional aim or committed attacks imply different torso, hand and backward-run poses. | Move left while attacking right, aim above and below the body, then change direction mid-attack. |
| Weapon ownership | A shared weapon, class-specific loadouts or equippable items imply different pickups, menus, saves and trial controls. | Diagram how a player acquires, equips, spends, restores and loses a weapon through death and Continue. |
| Movement and attack timing | Anticipation, air control, recoil, cancels and recovery determine which platforms remain reachable. | One uninterrupted run through a climb, lift, enemy and checkpoint. Include firing or attacking while airborne. |
| Research meaning | Pellets, bursts, area damage and delayed impacts change what a shot, hit or opportunity means. | One example event sequence with expected ammo, damage, accuracy and policy inputs. Compare with section 09. |

### Suggested implementation sequence

1. Use the new brief to decide what survives from the three existing operators. Earlier ideas such as a green protagonist, ribbons, 40-48 pixel height or a Strider-first prototype are candidates only. Existing references live in [the art folder](art-reference/character/) and the separate OneDrive concepts workspace.
2. Build one playable example in Transit Hub. Keep simulation responsive while animation frames advance at a deliberately chosen cadence. Test silhouette, foot contact and attack readability in the actual camera.
3. Exercise idle, start, stop, turn, rise, apex, fall, landing, wall contact, phase, damage and the chosen attack cycle. Include transitions between poses and the first frame after unpausing.
4. Compare against the current build with the same class, route and difficulty. Expand to the remaining variants only after the movement and weapon decisions are clear. Update the HUD and experiment fields for any new equipment state.

## 08 / Adaptive difficulty

The dissertation investigates reinforcement-learning-driven adaptive difficulty in a side-view exploration game. The software provides three selectable conditions. The exact human research question, primary endpoint, recruitment and analysis plan still need confirmation. The phrase **combat engagement** below means the presence of combat activity in a window. It cannot establish enjoyment or psychological engagement.

### What each condition does

| Condition | Runtime behaviour |
| --- | --- |
| Static | Balanced tier 2. No policy updates. This is the fixed comparison condition. |
| Rule based | Explicit observation rules select ease, hold or raise. The Q-table stays unchanged. |
| Q-learning | Greedy inference from a pretrained table. Online updates can be enabled or disabled. Local learned values can persist across runs. |

[DifficultyManager](../game/Synaptrace/Assets/Scripts/AI/DifficultyManager.cs) collects 20 seconds of active play per window. It observes changes in deaths, hazard hits, enemy defeats, impacts, completed encounters and newly visited eight-unit cells, plus combat exposure. Pause, menus and death screens stop active observation. An idle window holds the tier and ends the preceding learning transition. Teleport destinations are excluded from exploration progress.

[TabularDifficultyPolicy](../game/Synaptrace/Assets/Scripts/AI/TabularDifficultyPolicy.cs) combines three death buckets, three progress buckets, two engagement states and five tiers into **90 states**. Three actions move at most one tier. Restrictions prevent escalation after a death or without strong progress. A tie favours holding. The learning rate is 0.08 and the discount factor is 0.85. Reward is bounded between -5 and 5.

### Boundaries that protect the campaign

Tier 0 to 4 spans Assisted, Relaxed, Balanced, Focused and Intense. Enemy movement ranges from 0.75× to 1.15× and timing from 1.45× to 0.88×. Guards apply pacing changes between attack sequences. The Warden reads the tier for the next telegraph. The learner leaves platform positions, player physics, weapon damage and health alone.

### What the existing evaluation supports

The bundled model `sim-q-v1-seed73129-ep24000` used seed 73129, 24,000 simulated training episodes and 669,081 updates. Held-out evaluation used seed 981347 and 3,600 simulated episodes across five cohorts. The model reduced simulated deaths, yet experts had lower simulated reward than under Static. The simulator predates the class balance changes.

These results describe a synthetic model. They cannot demonstrate human preference, fairness or engagement. See the [training contract](../ml/README.md), [model card](../ml/models/MODEL_CARD.md) and [full evaluation](../ml/experiments/evaluation.md) for assumptions, weights and cohort results.

## 09 / Telemetry and weapon changes

### Find the records for a run

[GameDataPath](../game/Synaptrace/Assets/Scripts/Core/GameDataPath.cs) selects the data root. Without an override, the normal Windows player uses `%USERPROFILE%\AppData\LocalLow\Synaptrace\Synaptrace - The Severed City`. Use an explicit directory when reproducing results. Keep the entire run folder outside Git.

| Path below the selected data root | Contents and interpretation |
| --- | --- |
| `telemetry/<sessionId>.json` | [TelemetryTracker](../game/Synaptrace/Assets/Scripts/Telemetry/TelemetryTracker.cs) exports the campaign snapshot, starting settings, progress, outcomes, encounter totals and recent events. |
| `Synaptrace/ML/sessions/*.jsonl` | One policy log can span different telemetry sessions. Match each row's `telemetrySessionId` to telemetry `sessionId`. The policy's own `sessionId` is separate. |
| `Synaptrace/ML/learned-policy-v1.json` | Local learning can carry into later runs. Record the starting update count and model identity. |
| `developer/<export>/` | Settings > Developer tools > Export test bundle writes `manifest.json`, `telemetry.json` and `samples.csv`. It includes `decisions.jsonl` when a policy log is available. |

### A regression case for the next combat pass

One Vanguard trigger discharge consumes one round. Suppose four of the six pellets register enemy impacts. The expected deltas are **one shot, one successful shot and four hits**. Accuracy for this example is 1/1. The difficulty observation reads the change in `hitCount`, so these four hits alone can reach the highest progress bucket. Four hits do not imply four successful trigger actions.

[The controller](../game/Synaptrace/Assets/Scripts/Combat/PlayerWeaponController.cs) currently resolves impacts synchronously. The tracker clears a single `shotHasHit` flag on each shot. If delayed projectiles, bursts, damage over time or melee are introduced, explicitly define an attack and how later impacts belong to it. Test overlapping attacks, misses, multi-target damage and empty-magazine attempts. Version the metric if its meaning changes.

### Export limits and exclusions

The last 2,000 events and 14,400 samples are bounded histories. Samples arrive at up to 4 Hz in play. The last 240 rendered frames include menu time. Use campaign totals for whole-session counts. [DeveloperSession](../game/Synaptrace/Assets/Scripts/Core/DeveloperSession.cs) marks gameplay overrides and suspends adaptation for that session. Turning toggles off does not clear the mark. Read-only inspection and export are safe.

The automatic flag checks for `-runTests` or `-synaptrace-review`. A release smoke test launched with `-batchmode` alone can lack that flag. Keep all QA folders physically separate from participant data. Never infer eligibility from the flag alone.

## 10 / From preview to pilot data

**Proposed procedure for review with the supervisor.** The project has working measurement tools. Participant recruitment, sample size, consent, task duration, outcome priorities and handling of incomplete runs still need an agreed protocol. A manual pilot should reveal collection problems before formal trials.

### Before a run

1. Fix the build and model hashes, operator, weapon rules, task, time limit or completion rule, input device and instructions. Decide whether the Q-learning condition is frozen inference or online learning. Keep those conditions separate in the analysis.
2. Assign a non-identifying run code. Record the condition and order outside the game. Keep identity links separate. If each participant plays multiple modes, account for route familiarity and counterbalance the order.
3. Launch with a fresh directory. Check the title-screen class and mode because PlayerPrefs survive. Set the online-learning choice before the measured journey. Verify the model origin and starting updates. Start a new journey and check the recorded configuration.

```powershell
$run = Join-Path $env:LOCALAPPDATA 'Synaptrace\DryRuns\QA-001'
if (Test-Path $run) { throw 'Choose an unused run code' }
.\Builds\Synaptrace\Synaptrace.exe -synaptrace-data "$run"
```

### After a run

Keep overrides off. Record interruptions and failures. Preserve the original data directory after exit. If needed, export a developer bundle before leaving the game. Run the extractor on a working copy of the data. In PowerShell, explicitly write UTF-8 so CSV readers receive the expected encoding.

```powershell
$copy = "$run-copy"
if (Test-Path $copy) { throw 'Choose a new analysis copy' }
Copy-Item -LiteralPath $run -Destination $copy -Recurse
python ml/pilot_sessions.py "$copy" | Set-Content -Encoding UTF8 "$copy.csv"
if ($LASTEXITCODE -ne 0) { throw 'Check the source JSON before using the CSV' }
```

[The extractor](../ml/pilot_sessions.py) keeps the latest export per session ID for `SeveredCity-OpenWorld`. One player can create several sessions. Review continued starts, automation, overrides, changed settings, prior learning, missing fields and zero active time. Even an unflagged row needs reconciliation against the trial log.

Report completion over eligible starts and completion time for finishers separately. Use deaths per active minute and successful shots per shot only with positive denominators. Continued relay totals include earlier progress. If the question concerns enjoyment or engagement, collect an appropriate player-reported measure. See the [pilot guide](pixel-world-pilot.md).

## 11 / What the tests establish

**The refreshed Unity licence worked.** The following records belong to the 17 December preview. The Windows build and captures followed the final scenery fixes. Local evidence filenames below are relative to `Builds/PixelValidation/`, which Git excludes.

| Check | Recorded outcome | Evidence |
| --- | --- | --- |
| Unity EditMode | 18 passed, none skipped. Save fallback, unsupported versions and legacy world and art checks. | `final-edit.xml` |
| Unity PlayMode | 17 passed, none skipped. Campaign, travel, lifts, player physics, classes, damage, overrides and pilot metadata. | `final-play.xml` |
| Python | 13 passing tests for policy behaviour and pilot extraction. | [Test sources](../ml/tests/) and the command in section 12. |
| C# policy | 5,225 passing assertions against the actual Unity policy implementation. | [Stored result](../ml/experiments/csharp-test-results.json) |
| Windows builds | Development review and release players built successfully. | `final-windows.log` |
| Camera review | Ten 1600 × 900 world images across five districts. Train and camp placement corrected. | `FinalCamera/`, `FinalCamera.log` and `final-contact.png` |
| Packaged game | All 177 files matched the build. A fresh extraction loaded the OpenWorld level without a startup error. | `package-world.json` and `final-smoke.log` |

### What the checks cannot establish

The scripted [review player](../game/Synaptrace/Assets/Scripts/Core/RuntimeReviewCapture.cs) places the player at fixed viewpoints and freezes guards. Direct camera rendering fixed blank hidden-window captures. It excludes screen-space menus and the HUD. The release smoke check reached level initialization. Neither exercise completed an ordinary keyboard-and-mouse journey. Manual balance, performance across devices and interface readability still need review.

The development player exited successfully with a recurring **ComputeBuffer disposal warning**. Keep the log for investigation. Confirm whether it recurs during ordinary release play or repeated scene transitions before assigning a cause.

### Data check

The final PlayMode run produced 21 campaign records. All carried the automation flag, including two override sessions and two changed-settings sessions. Twelve had incomplete start metadata and no active play. The developer decision export linked to its telemetry session. These are software checks and contribute zero participant observations. See the [validation history](validation-results.md).

## 12 / Rebuild and verify

### Reproduce the checks

Run from the repository root on Windows with the matching Unity editor and Windows build support, Git LFS, Python 3.10+ and a .NET SDK. The checked-in PNGs and pretrained policy are sufficient to run the game. The training command `python ml/train.py` regenerates the model and evaluation outputs. Keep retraining separate from routine testing.

```powershell
python -m unittest discover -s ml/tests -p "test_*.py" -v
python ml/tests/run_csharp_tests.py
```

In Unity, use **Synaptrace > World > Validate Open World Routes** to check supports, gaps and clearance. **Build Complete Open World** regenerates the launch scene. Use it only when regeneration is intended. Run both test platforms in Test Runner or use the batch commands below with the project closed in the editor. The example uses fresh evidence and data paths.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe'
$project = (Resolve-Path 'game/Synaptrace').Path
$out = Join-Path $PWD ("Builds\Check-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $out -ErrorAction Stop | Out-Null
foreach ($suite in 'EditMode','PlayMode') {
  & $editor -batchmode -nographics -projectPath $project -runTests `
    -testPlatform $suite -testResults "$out\$suite.xml" -logFile "$out\$suite.log" `
    -synaptrace-data "$out\Data-$suite" | Out-Null
  if ($LASTEXITCODE -ne 0) { throw "Check $suite.log" }
  [xml]$xml = Get-Content -Raw "$out\$suite.xml" -ErrorAction Stop
  if ($xml.'test-run'.result -ne 'Passed') { throw "Review $suite.xml" }
}
```

### Create the Windows players

Archive any baseline you still need before rebuilding. [ReleaseBuild](../game/Synaptrace/Assets/Scripts/Editor/ReleaseBuild.cs) reuses `Builds/Synaptrace` and `Builds/ReviewPlayer`. The Unity Build menu exposes each player separately. For both, continue in the same PowerShell session.

```powershell
& $editor -batchmode -nographics -quit -projectPath $project `
  -executeMethod Synaptrace.EditorTools.ReleaseBuild.WindowsReviewAndRelease `
  -logFile "$out\windows.log" -synaptrace-data "$out\Data-Build" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Review windows.log' }
```

Confirm two `PLAYABLE BUILD` lines. Review Git status for generated solution, controller, texture metadata or project settings changes. Inspect diffs individually. The build method creates players only. Update the quick-start guide and package the release separately, excluding debug and backup folders. Extract to a new folder and smoke-test with isolated data.

## 13 / Manual acceptance sheet

**These manual checks are still open.** Use a disposable directory and normal speed. Record build hash, operator, condition, learning setting, input device, display size and observations. Keep sandbox runs separate from normal play. A scripted jump or image is useful evidence for only part of this checklist.

| Test | Action and pass criterion |
| --- | --- |
| Launch and UI | Start fresh, pause with Escape, open settings, journal and map. Resize the window. Inputs should never leak into combat behind a menu. Check prompts and HUD against all five skies. |
| Hub movement | Tap and hold jump, reverse, leave a ledge late, jump on landing, slide and jump off a wall. Verify predictable takeoff and a clear landing pose. Ride a lift while releasing jump. |
| Full route | Climb all four relay paths and interact twice at one relay. Enter each lower route, collect a memory, ride the recovery lift and cross each boundary in both directions. Confirm no duplicate progress. |
| Rest and recovery | Activate all six camps. Check the stove, refill and save. Travel to an unlocked district and use a conduit. Die, quit and Continue. Check the checkpoint, memories, relay count and replenishment. |
| Combat | For all three current classes, face both ways, move opposite aim, fire and charge in air, empty a magazine, reload and use Q. Check ammo, cooldown, hit feedback, muzzle alignment, health and phase protection. |
| Readability | Approach each enemy type at normal speed. Identify warning, attack and recovery. Separate damaging effects from scenery, especially the Warden glow and red background. |
| Warden and ending | Approach early, then with four relays. Reach both cover decks. Test death during a volley, re-entry and all three phases. Win, transmit, view results and verify saved completion. |
| Study rehearsal | Run a fresh example per condition. Confirm the initial settings, active seconds, decision joins, counts, model updates and review flags against the run log. Deliberately modify a separate QA session and verify suspension. |

### Evidence to attach to a failure

Record exact reproduction steps, expected and observed results, location, whether a reload changes the outcome and the earliest affected build. Attach the relevant log, capture and anonymised export if appropriate. Recheck the same route after a fix.

### Repeat the camera review

```powershell
.\Builds\ReviewPlayer\Synaptrace.exe -batchmode -force-d3d11 `
  -screen-fullscreen 0 -screen-width 1600 -screen-height 900 `
  -synaptrace-review "$out\Frames" -synaptrace-data "$out\Data-Camera" `
  -logFile "$out\camera.log" | Out-Null
```

Use a fresh `$out` from section 12. Check `Frames/capture-complete.txt`, ten nonblank PNGs and the log. Review the menus and HUD in a visible game window.

## 14 / Work order and brief

### Recommended order of work

| Priority and owner | Deliverable | Evidence that closes it |
| --- | --- | --- |
| 1. Gideon and developer | Review Counterpart and settle locomotion and weapon behaviour. | A decision on silhouette, class model, aiming, attack timing, resources, movement and event definitions. List intentional changes to 1.1 behaviour. |
| 2. Developer and playtester | One playable character and combat example in Transit Hub. | Normal-speed recording, representative poses, route comparison, damage and shot-count checks. Confirm the design before multiplying art across variants. |
| 3. Developer | Apply the approved controls and animation across the chosen roster, HUD, pickups and save flow. | Route, class, pause, save, combat and telemetry tests pass. A clean Windows package survives the section 13 playthrough. |
| 4. Researcher and supervisor | Agree the protocol and rehearse each condition on one build. | Trial log reconciles to exports, no unintended prior learning, documented missing data and a reproducible analysis procedure. |
| 5. Researcher | Freeze versions and collect approved study data. | Archive build, policy, protocol, anonymised source data and analysis code. Separate simulator results, pilot observations and participant findings. |

### Ready-to-use continuation brief

> Continue Synaptrace on `feature/pixel-world` in `game/Synaptrace`. Read this handoff and inspect the current diff. The validated playable baseline is `8478a7a`. The 1.1 source has already been recovered. Preserve both recovery stashes and the archived builds.
>
> The pixel environment is approved. Review the Counterpart study and its scale test before changing the player. The current pass covers art and animation studies only. When movement and combat are agreed, start with one playable Transit Hub example. Keep the campaign route, checkpoint IDs and experiment conditions comparable. State any intentional change to damage, shot counting, policy inputs or save compatibility.
>
> Check the full route, UI and telemetry in isolated data folders. Report what changed, which checks ran, the build and commit, limitations and the next decision. Never mix automated or developer-modified sessions into participant findings.

### Where to look next

Use the [README](../README.md) for project orientation, the [player guide](playable-game-guide.md) for controls, the [pilot guide](pixel-world-pilot.md) for collection and the [test history](validation-results.md) for evidence. The [Unity prototype](unity-prototype-foundation.md) and [semi-open world](semi-open-world-foundation.md) documents preserve earlier design context. Check current source before relying on a historical detail.

## 15 / Artifact register

### Files on the original Windows machine

All paths here start at the game repository root. The local `Builds` directory is ignored by Git. A fresh checkout contains the source, PNGs, model, docs and tests. Rebuild the players or transfer the intact archive to play elsewhere. The machine-specific shortcut will not travel with the ZIP.

| Purpose | Path or item |
| --- | --- |
| Isolated launch | `Builds/Play Pixel Preview.lnk`. Uses the separate preview data root described in section 02. |
| Release player | `Builds/Synaptrace/Synaptrace.exe` and `PLAY.txt` beside it. Keep both runtime folders, Unity libraries and the data directory together. |
| Transfer to another PC | `Builds/Synaptrace-Windows-1.2.0-preview.1.zip`. Extract the entire 177-file archive, then run the player inside the Synaptrace folder. |
| Previous version | `Builds/Synaptrace-Windows-1.1.0.zip` and the copies under `Builds/PixelValidation/previous-1.1.0/`. Use separate data directories for comparison. |
| Review build | `Builds/ReviewPlayer/Synaptrace.exe`. The explicit review argument runs scripted captures in this build. |
| Visual references | `Builds/PixelWorld.html` is the offline study. `Builds/PixelValidation/final-contact.png` is the montage of Unity captures. |
| Test records | `Builds/PixelValidation/` holds the final XML reports, Windows logs, camera PNGs, package manifest, extracted test copy and isolated QA data. |

### Fingerprints for reproducibility

The preview ZIP is **56,337,180 bytes**. The SHA-256 below identifies the exact tested local archive. A rebuild may produce a different archive even if game code is unchanged.

```text
683b8c467a471c83774445ee30ecab3da4dd398e775c24bda18c8aa3ee6a6b3c
```

The [training export](../ml/models/difficulty-policy.json) and [Unity resource](../game/Synaptrace/Assets/Resources/Synaptrace/ML/difficulty-policy.json) matched byte for byte when checked. Both had the following SHA-256. A locally learned table may differ.

```text
41a5ca07d19183d5a552ee28650ac17b932cf0f891b1134038fcd033f24b1405
```

```powershell
Get-FileHash -Algorithm SHA256 Builds/Synaptrace-Windows-1.2.0-preview.1.zip
Get-FileHash -Algorithm SHA256 ml/models/difficulty-policy.json
Get-FileHash -Algorithm SHA256 game/Synaptrace/Assets/Resources/Synaptrace/ML/difficulty-policy.json
```

Record the commit, game version, build hash, model hash, online-learning choice, operator and condition for any later pilot. Preserve the original archive and evidence alongside a new version when the player or weapon rules change.
