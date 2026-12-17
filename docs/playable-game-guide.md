# Playing and evaluating Synaptrace

## Journey

Launch `Builds/Synaptrace/Synaptrace.exe`, or open `game/Synaptrace` with Unity 6000.3.10f1 and run `Assets/Scenes/OpenWorld.unity`. The main Windows output is a release build. The separate `Builds/ReviewPlayer` development build supports explicit scripted captures; ordinary launches do not run that review script.

Choose Vanguard, Strider, or Engineer to explore the Severed City. Follow the district's illuminated upper platforms to the relay, approach the terminal, and press E. The first four districts each hold one required relay. Their lower service passages contain memories, supplies, and return lifts. Signal Spire holds the fifth memory and final encounter. Once all four relays are restored, the Warden activates when you enter its arena. Defeating it unlocks the terminal at the eastern end; press E to complete the journey.

Move with A/D, jump with Space, aim with the mouse, hold left mouse for primary fire, and hold/release right mouse for a charged bolt. Q uses your class ability. Shift phases through enemies and boss pulses; firing no longer cancels an operator's phase. R reloads, F5 returns to the checkpoint, Escape pauses, M opens the map, and J reads memories. Acceleration, braking, jump buffering and coyote time smooth movement while preserving the shared jump geometry.

Regional checkpoints activate on proximity, restore health/ammo, and unlock map travel. Conduits return to Transit Hub. An additional checkpoint precedes the Warden. Death resets the Warden's health and projectiles and restores your resources with 1.25 seconds of protection. Duplicate relay and fragment interactions do not count twice.

## Classes and survivability

| Class | Health / damage multiplier | Weapon / magazine | Q ability / cooldown |
| --- | --- | --- | --- |
| Vanguard | 150 / 0.80× | Breach cannon, six-pellet primary / 12 | Bulwark, 70% additional reduction for 3 seconds / 12 seconds |
| Strider | 110 / 1.00× | Pulse carbine, rapid single projectile / 24 | Overdrive, firing interval ×0.60 for 4 seconds / 10 seconds |
| Engineer | 125 / 0.95× | Arc rifle, two-pellet primary and deeply piercing bolt / 18 | Repair 50 HP / 14 seconds |

Switch from the title's Choose class button or Settings → Operator classes within 3 m of the active checkpoint. A switch preserves the fraction of remaining health, replenishes the new weapon, and retains any remaining ability cooldown (capped to the new class's cooldown). Selection is stored in PlayerPrefs and applies to new/continued journeys.

Ordinary contact deals 14 base damage; rush, ranged and heavy attacks deal 20, 16 and 26. Warden contact deals 26 and pulses deal 20. Class armor and Bulwark reduce these values. A hit grants 0.85 seconds of protection, preventing contact stacks from defeating the player immediately. After six seconds without damage, health recovers at 8 HP/second. Ground corruption deals 25 base damage per protected interval and bypasses the phase dodge. Falling out of the world returns to the checkpoint.

## Settings → Developer tools

The game pauses while these tools are open. No testing override is active on a fresh session.

- **Overview:** rolling FPS, mean and 95th percentile frame times, peak frame time, managed memory, display size, fixed step, position/velocity, grounded/wall/phase states, class/health, shots, successful shots, impacts, accuracy, damage, deaths, retries, defeats, encounter count, active time, abilities and reloads. Successful-shot accuracy counts a multi-pellet or piercing shot once; impacts count each hit.
- **Combat & sandbox:** invulnerability, infinite ammunition, frozen guards/boss, 0.25×/0.5×/1× playback, resource and ability reset, a 500-HP target, a queued 20-damage hit, checkpoint return, and an optional F3 overlay. A queued hit waits for spawn/hit protection and invulnerability to end.
- **AI & experiment:** condition/tier, decisions, updates, last observation/action/reward, window remaining, model origin, online-learning switch, confirmed policy reset, and a local test label.
- **Event history:** session, class, encounter, damage, death, retry, jump, phase, reload, ability, enemy defeat, completion, override and export events.

**Export test bundle** writes a timestamped folder under `<data root>/developer/`. It contains `manifest.json` (version, label, class, condition and overrides), `telemetry.json` (totals, encounters and event history), `samples.csv` (elapsed real time, position, health, ammunition and frame timing), and `decisions.jsonl` (AI observations and decisions). **Open export folder** opens the last successful bundle. Nothing is uploaded.

Frame statistics use the latest 240 rendered frames, including menu time. Peak includes scene startup. Gameplay samples are taken up to four times per real second while playing and retain the most recent 14,400 samples; events retain the most recent 2,000 rows. Active play and encounter duration exclude menus and use game time, so slow motion changes their rate. These are runtime diagnostics, not GPU profiling or a hardware benchmark.

Any gameplay override permanently labels the current session as modified and suspends adaptive decisions/learning. Resetting toggles restores normal controls but retains that label. Start or continue from the title to begin a fresh unmodified session. Read-only inspection, exporting and the overlay do not mark a session. Existing learning before a test override is retained; comparisons should begin with the same baseline policy.

## Saves

Journey saves use versioned JSON (`journey-v1.json`) and an atomic replacement backup (`.bak`). Continue restores checkpoints, relays, memories, elapsed journey time, and boss completion. The player returns to the last checkpoint with a replenished core. Ordinary defeated guards and spent caches are session state and repopulate on relaunch; they are not serialized individually.

On Windows the release normally stores data beneath `%USERPROFILE%/AppData/LocalLow/Synaptrace/Synaptrace - The Severed City/`. Earlier editor settings may use a different persistent folder. The argument `-synaptrace-data <absolute-directory>` explicitly selects a data folder and isolates automated reviews from personal saves.

The game saves at checkpoints, relay/fragment collection, pauses, travel, periodically during gameplay, and on exit. New Journey asks before replacing an existing journey. A damaged primary JSON can fall back to the last valid backup. A write failure appears as a save-status message.

## Research conditions

Settings expose Static, Rule based, and Q-learning. Developer tools show policy observations, decisions, rewards and model origin; their optional live overlay can be toggled with F3. Pause, title, death, and completion screens do not accrue active learning time.

The model is a tabular Q table, not a neural network. Its schema, deterministic trainer, reward, bounded actions, online updates, and evaluation are documented in [ml/README.md](../ml/README.md). Play telemetry exports as JSON; policy decisions use JSON Lines. A shared policy session identifier links decisions to their telemetry companion.

For controlled comparisons, assign conditions externally and keep class and condition fixed for each run. Use a fresh data directory per participant/condition, reset the learner to the bundled policy before comparable runs, and disable online learning in Developer tools when evaluating a fixed policy. Online-learning carryover otherwise changes later runs. Volume, class and mode preferences use Unity PlayerPrefs and are separate from the data-directory override. Freely switched casual sessions are not randomized trials.

Evaluation uses synthetic novice, intermediate, expert, learning, and fatigue cohorts. It provides software verification and simulator comparison only. Human recruitment, consent, study design, statistical power, and engagement measurement remain research activities outside this implementation.

## Visuals and audio

The campaign uses a smooth side camera, layered parallax architecture, tile detail, haze, and foreground framing. Each operator is assembled from original beveled armor shapes and animated continuously: stride, breathing, landing compression, airborne tuck, phase lean, smoothed aiming, recoil and magazine motion. Both hands follow the weapon's grip points; the support hand follows the magazine during reload. Class colors, armor proportions, equipment, and active ability fields distinguish the operators. Physics and rendering are two dimensional.

Earlier ARIA atlases and portraits are retained in Resources with their [generation provenance](../assets-external/aria-silver-generation.md). They are no longer the primary campaign characters. Legacy prototype scenes retain their earlier sprites and weapon controls.

Kenney industrial tiles are CC0; source and credit records are retained. Ambient music and cues are synthesized locally from original waveforms and require no account, server, downloaded audio, or paid API.

## Verification scope

Test outputs live in `Builds/Validation`; Windows-player review captures live in `Builds/Review`. The world generator checks interaction supports, staircase rises/gaps, connections, and recovery exits. PlayMode traversal tests use the actual hitbox and Box2D simulation.

The final pass results are recorded in [validation-results.md](validation-results.md). Scripted screenshots verify rendering; they do not substitute for extended human playtesting, controller/accessibility review, or performance measurements across hardware.
