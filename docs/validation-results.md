# Synaptrace validation

## Pixel world preview 1.2.0-preview.1 — 17 December 2026

Unity 6000.3.10f1 ran the campaign checks on Windows using separate data directories. The previous operators, weapons and loadouts remain in this build.

| Check | Result | Local evidence |
| --- | --- | --- |
| Unity EditMode | 18 of 18 passed | `Builds/PixelValidation/final-edit.xml` |
| Unity PlayMode | 17 of 17 passed | `Builds/PixelValidation/final-play.xml` |
| Policy and pilot export tests | 13 of 13 Python tests passed | `python -m unittest discover -s ml/tests -p "test_*.py"` |
| C# policy contract | 5,225 assertions passed | `ml/experiments/csharp-test-results.json` |
| Windows review and release players | Both built successfully | `Builds/PixelValidation/final-windows.log` |
| World camera | Ten 1600 × 900 frames from five districts, including the Warden approach | `Builds/PixelValidation/FinalCamera/` |
| Extracted Windows release | All 177 files matched the source build. The extracted player loaded OpenWorld. | `Builds/PixelValidation/package-world.json` and `Builds/PixelValidation/final-smoke.log` |

PlayMode coverage includes the five district layers, six camps, jump release, lift launches, checkpoint recovery, relay routes, the Warden gate and class change tracking. The CSV extractor flagged all 21 campaign sessions from this test run as automated. The developer export linked the decision log to its telemetry session. These records must stay out of participant results.

The scripted review moves the player to fixed positions and freezes nearby enemies. In batch mode the development player renders the world camera directly, which excludes screen-space menus and the HUD. This check caught a cropped train below its track and a camp overhanging the arena ledge. Both were corrected without moving the checkpoint or changing platform geometry.

The archive is `Builds/Synaptrace-Windows-1.2.0-preview.1.zip`. The startup check used an isolated save directory. The review player exited successfully with the existing ComputeBuffer disposal warning on shutdown. A manual playthrough, balancing and participant evaluation are still outstanding.

## Operator and developer-tools upgrade — version 1.1.0, 13 September 2026

The campaign now creates continuous joint rigs for Vanguard, Strider and Engineer. The upgrade changes movement acceleration/braking, aim smoothing, weapon grip/reload/recoil motion, class weapons and abilities, health/damage/recovery, and Settings telemetry/sandbox controls. The world, save format and bundled Q-table remain compatible.

| Check | Result | Evidence |
| --- | --- | --- |
| Unity EditMode | 18/18 passed | `Builds/Validation/upgrade-editmode.xml` |
| Unity PlayMode | 14/14 passed | `Builds/Validation/upgrade-playmode.xml` |
| Python policy tests | 10/10 passed | `python -m unittest discover -s ml/tests -p "test_*.py" -v` |
| Windows review and release builds | Both succeeded | `Builds/Validation/windows-upgrade-final.log` |
| Rendered upgrade review | 22 captures at 1600 × 900 | `Builds/Review-Upgrade-Final/` |

The four added PlayMode tests cover nonlethal damage, repeated-hit protection, invulnerability, lethal damage/respawn recovery, class weapon/health changes, Engineer repair and cooldown, infinite ammunition, sticky learner suspension, labelled export files, paused damage rejection and finite attached weapon grips. The existing campaign, traversal and adaptation suites pass alongside them. The new Python test rejects developer-modified replay transitions and transitions across class changes.

Final review covers title/arrival, all three operators at idle, two continuous stride moments, firing and reload, class selection, and all four developer tabs. Visual inspection corrected elbow/knee bend direction, stride rate and the supply-cache styling. The review invokes combat and class APIs, supplies velocity to the rig while holding the body in place, and isolates data beneath `Builds/ReviewData-Upgrade-Final`; it does not simulate a manual mouse/keyboard playthrough. JSON/CSV export contents were checked for expected events, finite numeric samples, ordered timestamps and test/learning metadata. No managed exception appeared in the final player log. The previously observed engine ComputeBuffer shutdown warning remains.

The 1.1.0 release is archived with its runtime files and quick-start guide as `Builds/Synaptrace-Windows-1.1.0.zip`. The final rendering adjustments were checked through rebuilt Windows players after the full gameplay suite passed. They do not change combat rules or traversal geometry.

The class balance has not been calibrated in a human play study. The earlier simulator's published results describe its original synthetic assumptions and do not establish efficacy for the new health/class rules. Runtime frame measurements include startup/menu overhead, and scripted captures are rendering checks rather than a hardware benchmark.

## ARIA redesign — version 1.0.1

The silver-haired adult heroine replaces the primary gameplay atlas and title portrait. Both assets are native RGBA PNGs with transparent backgrounds, and the previous atlas remains available as a fallback. Pose-specific pelvis and hand anchors align the new longer-haired silhouette with the existing character body and weapon.

Both the Windows release and review-player builds succeeded (`Builds/Validation/windows-aria-redesign.log`). The focused review produced the title, arrival and all eight character poses at 1600 × 900 in `Builds/Review-Aria`; no managed exception appeared in `Builds/Validation/player-aria-review.log`. The review holds the player in place and applies each pose explicitly, so it verifies rendering and weapon attachment rather than movement timing. The gameplay, collision geometry and ML policy were unchanged; the earlier full test results below remain the baseline. This cosmetic update was checked through compilation and rendered-player review without repeating the full test suites.

Historical release: `Builds/Synaptrace-Windows-1.0.1.zip`. The 1.0.0 archive is retained. Artwork dimensions, reference usage and exact generation prompts are in [the redesign provenance](../assets-external/aria-silver-generation.md).

## Campaign implementation baseline — version 1.0.0

Validated the active project at `game/Synaptrace` using Unity 6000.3.10f1 on Windows. Generated outputs under `Builds/` are local artifacts and are ignored by Git.

| Check | Result | Evidence |
| --- | --- | --- |
| Unity EditMode | 18/18 passed | `Builds/Validation/editmode-final.xml` |
| Unity PlayMode | 10/10 passed | `Builds/Validation/playmode-final.xml` |
| Python policy tests | 9/9 passed | Reproduce with `python -m unittest discover -s ml/tests -p "test_*.py" -v` |
| Actual Unity C# policy contract | 5,225 assertions passed | `ml/experiments/csharp-test-results.json` |
| Offline training | 24,000 synthetic episodes; 669,081 Q updates | `ml/models/difficulty-policy.json` |
| Held-out simulator evaluation | 3,600 episodes across five cohorts and three modes | `ml/experiments/evaluation.md` and companion JSON/CSV |
| World route validation | Passed: five connected regions, 400 world units, 107 terrain rectangles | `game/Synaptrace/TestResults/open-world-route-validation.txt` |

The Unity tests cover existing combat and campaign behavior, save backup recovery, progression restoration, relay and fragment idempotency, boss-gated completion, adaptation mode isolation, pause gating, bounded enemy changes, and actual Box2D traversal. Traversal checks use the real player dimensions and gravity for the four required relay staircases, street gaps, Spire approach and cover, and all eight underground recovery lifts. Analytical route validation separately verifies full-width supports and clearances.

The trained model packaged in Unity is byte-identical to the Python export. Windows file SHA-256: `41a5ca07d19183d5a552ee28650ac17b932cf0f891b1134038fcd033f24b1405`. This is a raw-byte hash; line-ending conversion changes it without changing the policy's numeric values. The trainer hashes the written file to account for platform line endings.

## Windows build and visual review

Both final Windows builds succeeded. The release executable is `Builds/Synaptrace/Synaptrace.exe`; keep its accompanying data and runtime files beside it. `Builds/Synaptrace-Windows-1.0.0.zip` packages the playable release and a quick-start text file, excluding debug symbols. A separate development executable at `Builds/ReviewPlayer/Synaptrace.exe` supports scripted review. Build evidence is in `Builds/Validation/windows-release.log`.

Rendered screenshots at 1600 × 900 are in `Builds/Review`. The review covers the title, arrival, each of the five district relay areas, lower-route landmarks, Warden arena, world map, and journal. A separate data folder (`Builds/ReviewData`) isolates the walkthrough's saves and ML exports. The review freezes the player's body and disables ordinary guards after arrival so screenshot framing is stable; it is not a manual combat playthrough. The review command runs only when explicitly requested in a development build.

Visual corrections after the full Unity suites addressed linear-space terrain colors, scenery density, HUD symbol transforms, title text contrast, character scale and weapon grip, and soft interaction glows. They do not alter route geometry. The rebuilt player verifies final compilation and rendering. Runtime review output is `Builds/Validation/player-review.log`.

## Practical limits

The final review produced 13 rendered screenshots without managed exceptions or reported build failures. Unity emitted a ComputeBuffer disposal warning during player shutdown; this remains in the review log and has not been traced to a game-owned allocation.

This is a playable side-view campaign with 2.5D sprite presentation and 2D physics. The heroine uses eight prerendered poses; there is no rigged 3D animation system. Keyboard and mouse are the supported control scheme. Extended manual balancing, controller/accessibility testing, and performance measurements on other hardware have not been completed.

Simulator evaluation validates the pipeline and measures behavior under the documented synthetic assumptions. It does not establish improved engagement in humans. The policy reduced simulated deaths with trade-offs, including lower expert reward than the static baseline. Human-player evaluation and tuning remain research work.
