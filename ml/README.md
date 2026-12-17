# Synaptrace adaptive difficulty

The game includes a working tabular reinforcement-learning controller, a rule baseline, and a static baseline. It trains a compact policy offline, runs inference in Unity without an external service, and can update and save that policy from gameplay observations. The shipped policy is trained on a **synthetic player simulator**. It is not a human-trained model or evidence that adaptation improves player experience.

## Run the complete pipeline

Python 3.10+ is sufficient; no Python packages, GPU, API key, or network connection are required.

```powershell
python ml/train.py
python -m unittest discover -s ml/tests -p test_*.py -v
python ml/tests/run_csharp_tests.py
```

The final command also needs an installed .NET SDK. It compiles the actual `TabularDifficultyPolicy.cs` used by Unity and checks its behavior against Python's reference implementation. Unity PlayMode tests in `AdaptiveDifficultyPlayModeTests.cs` additionally exercise mode isolation, pause gating, and enemy pacing. The parent game's Unity test workflow runs those tests.

Training defaults to seed `73129`, 24,000 episodes, and 36 observation transitions per episode. The export contains 669,081 valid engaged-to-engaged Q updates. Evaluation uses a separate seed, 3,600 simulated episodes across five cohorts and all three modes, and never updates the evaluated table.

Outputs:

- `models/difficulty-policy.json`: portable model, including Q values, visit counts, dimensions, seeds, and provenance.
- `../game/Synaptrace/Assets/Resources/Synaptrace/ML/difficulty-policy.json`: identical model packaged in the playable game.
- `experiments/evaluation.json`, `.csv`, and `.md`: actual measured simulator results and methodology.
- `experiments/csharp-test-results.json`: actual C# parity and invariant test result.

## Runtime behavior

The controller observes 20 seconds of active play at a time. Title, pause, death screens, and completion screens do not advance the window. Telemetry deltas include deaths, hazard hits, enemy defeats, successful weapon hits, completed encounters, and newly visited 8-unit world cells. Enemy proximity and an engaged Signal Warden contribute combat exposure. Teleport destination cells do not count as exploration progress. Windows with no combat exposure, hits, defeats, or encounter completion hold difficulty and break the learning transition.

State is `((deathsBucket * 3 + progressBucket) * 2 + engaged) * 5 + currentTier`, giving 90 states:

- Deaths: 0, 1, or 2+ during the observation window.
- Progress: none; some new exploration or successful hits; or 3+ new cells, 4+ successful hits, an enemy defeat, or encounter completion.
- Engagement: combat observed or a measured combat/encounter outcome.
- Current difficulty: one of five tiers.

Three actions ease, hold, or increase difficulty by one tier. Escalation is masked after any death, without clear progress, outside an engaged window, and at the upper tier. No action can exceed the five-tier range. Greedy inference uses the learned table; random exploration is restricted to offline training. Equal Q values prefer holding difficulty.

The Q update is `Q(s,a) += alpha * (reward + gamma * max_allowed Q(s',a') - Q(s,a))`, with `alpha=0.08`, `gamma=0.85`, and no future value at episode completion. Each new engaged observation rewards the preceding action, then selects the next action. Changing mode or crossing an idle/level boundary discards the preceding transition. Only RL mode changes Q values; rule and static modes are independent baselines.

Reward uses progress (0.6 per bucket), encounter completion (0.4 each, capped at two), defeats (0.15 each, capped at three), deaths (-1.75 each, capped at three), hazard hits (-0.15 each, capped at three), a small challenge term `(tier - 2) * 0.18` when progressing, -0.4 for no progress, and -0.04 for changing tier. Total reward is clamped to [-5, 5]. These weights are explicit design choices, not calibrated measures of enjoyment or flow.

| Tier | Label | Enemy movement | Alert, wind-up, recovery |
|---|---|---:|---:|
| 0 | Assisted | 0.75× | 1.45× |
| 1 | Relaxed | 0.88× | 1.22× |
| 2 | Balanced | 1.00× | 1.00× |
| 3 | Focused | 1.08× | 0.94× |
| 4 | Intense | 1.15× | 0.88× |

Enemy multipliers use a captured archetype baseline, so repeated application cannot compound. Changes take effect at patrol boundaries between attack sequences. Player movement, jump physics, health, weapon damage, enemy health, and world geometry are not modified by the learner. The Signal Warden also reads the selected tier for its next attack's telegraph duration.

## Player controls and saved data

The pause/research interface selects Static, Rule based, or Q-learning and shows tier, last action, observation, reward, and model provenance. Its reset control restores the bundled pretrained policy. Public runtime methods are `SetMode`, `CycleMode`, `ResetLearning`, `SaveLearning`, and `ExportSession`; all are on `DifficultyManager`.

Mode preference uses `PlayerPrefs` key `Synaptrace.Adaptation.Mode`; enum values 0/1/2 preserve old scene compatibility. Newly created managers default to Q-learning. The learned table is local at:

```text
<GameDataPath.Root>/Synaptrace/ML/learned-policy-v1.json
<GameDataPath.Root>/Synaptrace/ML/sessions/<session-id>.jsonl
<GameDataPath.Root>/Synaptrace/ML/sessions/<session-id>.telemetry.json
```

`GameDataPath.Root` defaults to Unity's persistent data directory. Launching with `-synaptrace-data <directory>` isolates a test or study's files. This does **not** isolate the separate PlayerPrefs mode selection; select the intended mode explicitly for each condition. Saved policy schema, dimensions, finite values, counters, and hyperparameters are validated; invalid saves fall back to the bundled model, then to a neutral table if the bundled model is invalid.

Online changes save every three decisions, at mode changes, on app pause, completion, and teardown. Automatic session export is enabled by default and occurs every three decisions, at completion, and during normal teardown. Completion export waits one frame so the telemetry includes the game's final completed state. Logs contain coarse gameplay counts and policy decisions; they do not transmit anything. The most recent 10,000 records are retained in memory. A process crash can lose records since the latest export.

To replay explicitly chosen exported gameplay logs into a newly trained policy:

```powershell
python ml/train.py --replay path/to/session.jsonl path/to/another-session.jsonl
```

Replay uses only consecutive Q-learning decisions from the same session and operator class, resets across idle/mode/level/class boundaries, excludes records labelled `developerModified`, and labels model provenance as containing explicit local gameplay replay. It is an offline training operation, not an automatic collection or upload mechanism.

Version 1.1.0 adds Settings → Developer tools. Gameplay overrides label the session and suspend both adaptation and online learning until a new/continued journey reloads the scene. Turning an override off does not remove that label. A class switch or online-learning toggle also breaks the previous learning transition. Developer exports include the class, condition and active overrides alongside session telemetry. Disable **Online learning** in the AI tab to evaluate fixed-policy inference without modifying gameplay.

The new class health, weapons and survivability rules change the gameplay distribution. The bundled simulator and its published evaluation remain the original baseline; they have not been recalibrated against the class update. Keep class fixed during comparisons and collect fresh held-out gameplay before making claims about the new balance.

## Experiment interpretation and limitations

The bundled policy is conservative in this simulator. It reduces simulated deaths in all tested cohorts, but it achieves lower simulated reward for experts than the static baseline and frequently chooses easier tiers. The full report includes that result; this is not a universal policy-performance claim. Coarse state buckets do not uniquely identify skill and have no long-term player-history feature. The hand-authored simulator cannot establish performance on real players or all world encounters.

For comparable study conditions, restore the same pretrained model before **each** participant/condition, explicitly select the condition and class, and isolate exported data. A saved Q-table carries learning across runs until reset; leaving it in place makes later RL runs start from a different policy. The static/rule modes do not mutate it, but subsequently selecting RL resumes it. Decide in advance whether the RL condition allows online learning. To keep the policy fixed while still running inference, disable Online learning in Settings → Developer tools → AI & experiment. Offline evaluation is already frozen. Record mode order, seeds, model hash, reset protocol, class and whether online learning was enabled, and counterbalance condition order when testing people.

The application and training pipeline are implemented; a consented human study and empirical tuning against held-out real gameplay remain separate research work.
