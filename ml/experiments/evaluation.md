# Synthetic policy evaluation

Synthetic simulator results only. Response curves and reward are design assumptions. These are not evidence of human enjoyment, flow, learning, or improved gameplay.

Paired random seeds across policies within each cohort; held-out evaluation seed; no Q updates during evaluation. Normal-approximation 95% CIs describe simulated episode mean rewards.

Model `sim-q-v1-seed73129-ep24000` trained for 24,000 episodes / 669,081 Q updates. Evaluation: 3,600 simulated episodes, seed 981347.

| Cohort | Policy | Deaths / episode | Mean tier (0–4) | Reward / window ±95% CI | Tier changes / episode |
|---|---|---:|---:|---:|---:|
| novice | static | 34.23 | 2.00 | -0.922 ± 0.026 | 0.0 |
| novice | rule-based | 19.32 | 1.02 | -0.180 ± 0.013 | 34.6 |
| novice | q-learning | 11.78 | 0.47 | 0.198 ± 0.018 | 35.3 |
| intermediate | static | 7.98 | 2.00 | 0.659 ± 0.018 | 0.0 |
| intermediate | rule-based | 16.57 | 2.54 | 0.168 ± 0.013 | 36.3 |
| intermediate | q-learning | 2.70 | 0.58 | 0.737 ± 0.012 | 37.4 |
| expert | static | 1.78 | 2.00 | 1.030 ± 0.012 | 0.0 |
| expert | rule-based | 6.94 | 3.64 | 0.945 ± 0.015 | 19.2 |
| expert | q-learning | 1.55 | 0.83 | 0.844 ± 0.013 | 31.1 |
| learning | static | 13.07 | 2.00 | 0.340 ± 0.022 | 0.0 |
| learning | rule-based | 16.38 | 2.20 | 0.132 ± 0.013 | 35.7 |
| learning | q-learning | 4.23 | 0.51 | 0.626 ± 0.014 | 38.4 |
| fatigue | static | 6.41 | 2.00 | 0.737 ± 0.017 | 0.0 |
| fatigue | rule-based | 15.00 | 2.88 | 0.298 ± 0.014 | 32.7 |
| fatigue | q-learning | 2.16 | 0.76 | 0.782 ± 0.012 | 32.7 |

The reward weights controlled progress, survival, and some extra challenge. A policy can optimize this assumed score without improving a human player's experience. Live adaptation uses measured game telemetry and a persisted Q-table, but its real-world benefits require a separate consented, counterbalanced player study.
