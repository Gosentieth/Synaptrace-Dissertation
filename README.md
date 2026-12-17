# Synaptrace — The Severed City

A Unity side-view exploration game and Computer Science dissertation project investigating reinforcement-learning-driven adaptive difficulty.

Start with the [December 2026 project handoff](docs/project-handoff.md) for the playable baseline, the open character and weapon decisions, build instructions, evidence and pilot checklist.

The default campaign connects **Transit Hub**, **Wreckage Basin**, **Sunken District**, **Neural Facility**, and **Signal Spire**. Restore four relays, uncover five memories, and defeat the three-phase Signal Warden to complete the transmission. Checkpoints, saved progression, regional fast travel, recoverable underground routes, and rooftop caches support exploration.

## Pixel world preview

Open [the interactive world study](assets-external/pixel-world/index.html) locally to try the five districts and camp. The preview uses a temporary runner. The Unity campaign keeps the three 1.1 operators and their aiming rigs while character design is being developed separately.

The [Counterpart character study](assets-external/biological-identity/index.html) explores one engineered shapeshifter in two forms. Open it locally and choose **Motion** to compare the 44-pixel figure in Transit Hub and Neural Facility. The [art direction notes](assets-external/biological-identity/README.md) cover the revised character, sprite scale, animation timing and open gameplay questions.

The 1.2 preview introduces original layered pixel scenery, 16-pixel platform tiles, four enemy strips, a dedicated Signal Warden and camps at all six save points. Tap jump for a short hop or hold for the full ascent. The campaign uses the existing collisions, save IDs and difficulty policy.

See the [preview validation results](docs/validation-results.md) and [pilot checks](docs/pixel-world-pilot.md) before collecting data.

## Play

The local Windows preview shares the 1.1 save location by default. Use a separate data directory for testing. Compiled builds are excluded from Git.

- Windows executable: **Builds/Synaptrace/Synaptrace.exe**.
- Extract **Builds/Synaptrace-Windows-1.2.0-preview.1.zip** in full before playing.
- Active Unity project: **game/Synaptrace**, Unity **6000.3.10f1**.
- Default scene: **Assets/Scenes/OpenWorld.unity**.
- Press **Enter** to begin or continue an existing save.
- Default window: **1600 × 900**, resizable; interface scales from **1280 × 720**.

| Input | Action |
| --- | --- |
| A / D or left / right arrows | Move |
| Space, W, or up arrow | Tap or hold to jump / wall jump |
| Shift | Phase dodge |
| Mouse | Aim |
| Hold left mouse | Primary fire |
| Hold and release right mouse | Charged piercing bolt |
| Q | Class ability |
| R | Reload |
| E | Restore relay, recover memory, use conduit, transmit |
| M | Map and discovered-checkpoint travel |
| J | Memory journal |
| Escape | Pause / resume |
| F5 | Return to checkpoint |
| F3 | Toggle live diagnostics after enabling it in Settings → Developer tools |

Camps restore health and ammunition when activated. Supply caches also respawn. Enemy attacks deal 14–26 base damage, with class armor applied afterward. Hits grant 0.85 seconds of protection from repeat damage; health regenerates at 8 HP/second after six seconds without damage. Corruption deals 25 base damage per protected interval and is not bypassed by phasing. Falling into the void still returns to the checkpoint.

| Class | Health | Primary weapon | Q ability |
| --- | ---: | --- | --- |
| Vanguard | 150, 20% armor reduction | Breach cannon / spread fire | Bulwark: 70% additional damage reduction for 3 s |
| Strider | 110 | Pulse carbine / rapid accurate fire | Overdrive: shorter firing intervals for 4 s |
| Engineer | 125, 5% armor reduction | Arc rifle / piercing charged bolt | Field repair: restore 50 HP |

Choose a class from the title or Settings, and switch near the active checkpoint. **Settings → Developer tools** contains performance, health, combat, movement and AI telemetry; event history; invulnerability, ammunition and enemy controls; slow motion; a practice target; and JSON/CSV export bundles. Testing overrides label the session and suspend adaptation/learning until a fresh journey session. The optional live overlay is off by default. See [the player guide](docs/playable-game-guide.md).

## Machine learning

The game implements **Q-learning** with 90 observation states and three actions: ease, hold, or raise enemy pressure. A reproducible Python trainer exports the policy consumed by Unity. The bundled policy was trained for **24,000 simulated episodes**, followed by **3,600 held-out simulated evaluation episodes**.

Bounded observation windows use deaths, hazard hits, combat exposure, weapon hits, defeated enemies, completed encounters, and new exploration cells. The policy can learn from actual gameplay and persist locally. It modifies enemy movement and attack timing within fixed limits, applying changes between attack sequences. It never moves platforms or changes the player's jump geometry.

Three selectable conditions support experiments:

- **Static:** fixed balanced enemy settings; no policy updates.
- **Rule based:** explicit performance rules; no policy updates.
- **Q-learning:** pretrained policy with optional local online updates.

The simulator is a synthetic behavioral model, **not human-player evidence**. Evaluation shows reduced simulated deaths with trade-offs, including lower expert reward than the static baseline. Improved human engagement and universal superiority are not established. See [ML implementation](ml/README.md), [model card](ml/models/MODEL_CARD.md), and [evaluation report](ml/experiments/evaluation.md).

## Build and validate

Open the project in Unity and choose **Synaptrace → World → Build Complete Open World** to regenerate the launch scene. Choose **Synaptrace → Build → Windows Playable Game** to build. The original Main and RuinedTransitHub scenes remain available after OpenWorld in build settings.

Unity Test Runner covers legacy combat/world checks, save recovery, campaign completion, adaptation isolation, and physical open-world traversal. The world menu also validates route supports and clearances.

    python -m unittest discover -s ml/tests -p "test_*.py" -v
    python ml/train.py
    python ml/tests/run_csharp_tests.py

For clean experiments or automated tests, launch with **-synaptrace-data <absolute-directory>** to isolate journey, telemetry, and learned policy files. Without that flag, data uses Unity's persistent data folder. See the [player and evaluation guide](docs/playable-game-guide.md) and [validation results](docs/validation-results.md).

## Assets and structure

The included Kenney Pixel Platformer Industrial Expansion is CC0, with 18 × 18 source tiles. [Asset credits](game/Synaptrace/Assets/Art/External/KenneyPixelIndustrial/CREDITS.md) retain provenance. The current operators and weapons use original code-generated armor shapes. Earlier ARIA artwork is preserved with [redesign prompts and provenance](assets-external/aria-silver-generation.md) and [earlier design](assets-external/aria-generation.md).

- **game/Synaptrace/** — active Unity project, editors, and tests.
- **ml/** — training, shared policy contract, model, and evaluation.
- **docs/** — current guide and historical dissertation notes.
- **assets-external/** — original pixel art source, interactive study and earlier art provenance.
- **Builds/** — local executable, screenshots, and test outputs, ignored by Git.

**game/Synaptrace2.0** is a separate older project and is not the active build target. Historical prototype documents describe earlier milestones; this README and the playable-game guide describe the current implementation.
