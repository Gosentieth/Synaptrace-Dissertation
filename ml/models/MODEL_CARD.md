# Synaptrace tabular difficulty model v1

| Field | Value |
|---|---|
| Model | `sim-q-v1-seed73129-ep24000` |
| Algorithm | Tabular Q-learning with valid-action masks |
| Dimensions | 90 states × 3 actions; 270 float values and 270 visit counters |
| Training | 24,000 synthetic episodes; 669,081 Q updates; seed 73129 |
| Evaluation | 3,600 held-out simulated episodes, paired seeds across modes; no evaluation-time learning |
| Windows export SHA-256 | `41a5ca07d19183d5a552ee28650ac17b932cf0f891b1134038fcd033f24b1405` |
| External dependencies | None for Unity inference; Python standard library for training |
| Personal data in bundled model | None; training generated entirely by the simulator |
| Intended use | Bounded combat-pacing adaptation in Synaptrace |

The simulator samples synthetic skill, gradual improvement or fatigue, random encounter variation, and exploration-only windows. Death and progress probabilities come from declared response-curve assumptions in `ml/policy.py`. No human gameplay dataset was used to estimate them.

Runtime inputs are coarse recent deaths/progress/engagement and the current tier. Outputs affect enemy movement and combat timing within explicit bounds, and the boss reads the selected tier for its next telegraph. The model does not generate maps, control the player, infer emotions, diagnose ability, or predict player enjoyment. It is not a neural network or an ML-Agents model.

The synthetic evaluation demonstrates executable training, inference, baseline comparison, and a reproducible artifact. It does not establish efficacy on human players. In particular the learned policy is conservative, expert simulated reward is below static, and decisions can alternate between adjacent tiers. It should be empirically tuned with held-out observations before using it to support dissertation claims about user outcomes.

The game optionally learns from real local gameplay during RL mode. Such a persisted model is a personalized derivative with `onlineUpdates > 0`; it differs from this bundled artifact. The reset control reloads this model and restarts transition history. Invalid/missing saved models fall back to the bundled model; a missing/invalid bundled model falls back to neutral Q values and reports this status to the player.
