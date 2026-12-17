"""Train, export, and evaluate a reproducible tabular difficulty policy."""
from __future__ import annotations

import argparse
from collections import defaultdict
import copy
import csv
import hashlib
import json
from pathlib import Path
import random
import statistics

from policy import (ACTIONS, STATES, HOLD, SimulatedPlayer, allowed, apply, encode, fresh_model,
                    learn, reward, rule_action, select, validate)

ROOT = Path(__file__).resolve().parent.parent
DEFAULT_MODEL = ROOT / "ml/models/difficulty-policy.json"
UNITY_MODEL = ROOT / "game/Synaptrace/Assets/Resources/Synaptrace/ML/difficulty-policy.json"
REPORT = ROOT / "ml/experiments/evaluation.json"


def train(episodes: int = 24000, seed: int = 73129, steps: int = 36) -> dict:
    rng = random.Random(seed)
    model = fresh_model(seed)
    for episode in range(episodes):
        sim = SimulatedPlayer(rng.uniform(0.08, 0.96), rng.randrange(2**31), rng.uniform(-0.002, 0.002))
        tier = rng.randrange(5)
        observation = sim.observe(tier)
        epsilon = max(0.06, 0.8 * (1 - episode / max(1, episodes)))
        for step in range(steps):
            state = encode(observation, tier)
            action = select(model, state, epsilon, rng)
            tier = apply(tier, action)
            next_observation = sim.observe(tier)
            if observation.engaged and next_observation.engaged:
                learn(model, state, action, reward(next_observation, tier, action), encode(next_observation, tier), step == steps - 1)
            observation = next_observation
    model.update(modelId=f"sim-q-v1-seed{seed}-ep{episodes}", provenance="Synthetic player simulator v1; no human training or efficacy validation",
                 trainingEpisodes=episodes, trainingUpdates=model["onlineUpdates"], onlineUpdates=0)
    # Rounding fixes a compact, stable interchange representation for Unity float parsing.
    model["qValues"] = [round(value, 7) for value in model["qValues"]]
    assert validate(model)
    return model


def replay_jsonl(model: dict, paths: list[Path]) -> int:
    """Replay explicitly provided local logs. Never infer transitions across mode/idle/session boundaries."""
    updates = 0
    for path in paths:
        previous = None
        for line in path.read_text(encoding="utf-8-sig").splitlines():
            row = json.loads(line)
            if row.get("developerModified", False) or row.get("mode") != "Q-learning" or row.get("operation") not in ("decision", "episode-complete"):
                previous = None
                continue
            if previous is not None and row.get("sessionId") == previous.get("sessionId") and row.get("operatorClass") == previous.get("operatorClass"):
                learn(model, previous["state"], previous["action"], row["reward"], row["state"], row["operation"] == "episode-complete")
                updates += 1
            previous = row if row["operation"] == "decision" else None
    if updates:
        model["modelId"] += f"-replay{updates}"
        model["provenance"] += "; explicit local gameplay log replay"
        model["trainingUpdates"] += updates
        model["onlineUpdates"] = 0
    return updates


def evaluate(model: dict, episodes: int = 240, seed: int = 981347, steps: int = 48) -> dict:
    rows = []
    cohorts = (("novice", 0.20, 0.0), ("intermediate", 0.52, 0.0), ("expert", 0.87, 0.0), ("learning", 0.24, 0.009), ("fatigue", 0.85, -0.01))
    for cohort_index, (cohort, skill, drift) in enumerate(cohorts):
        for mode in ("static", "rule-based", "q-learning"):
            totals = defaultdict(list)
            for episode in range(episodes):
                # Same player seed for each policy within a cohort; held-out from training.
                sim = SimulatedPlayer(skill, seed + cohort_index * 100000 + episode, drift)
                tier, previous_action = 2, HOLD
                deaths = completions = progress = changes = 0
                rewards, tiers = [], []
                for _ in range(steps):
                    obs = sim.observe(tier)
                    deaths += obs.deaths
                    completions += obs.encountersCompleted
                    progress += obs.progress
                    rewards.append(reward(obs, tier, previous_action))
                    tiers.append(tier)
                    action = HOLD if mode == "static" else rule_action(obs, tier) if mode == "rule-based" else select(model, encode(obs, tier))
                    assert allowed(encode(obs, tier), action)
                    changes += action != HOLD
                    tier, previous_action = apply(tier, action), action
                for name, value in dict(deaths=deaths, completions=completions, progress=progress, changes=changes,
                                        mean_reward=statistics.mean(rewards), mean_tier=statistics.mean(tiers)).items():
                    totals[name].append(value)
            row = dict(cohort=cohort, mode=mode, episodes=episodes, windows_per_episode=steps)
            row.update({f"{key}_mean": round(statistics.mean(values), 5) for key, values in totals.items()})
            row["mean_reward_95ci"] = round(1.96 * statistics.stdev(totals["mean_reward"]) / episodes**0.5, 5) if episodes > 1 else 0
            rows.append(row)
    return dict(schema="synaptrace.evaluation.v1", model_id=model["modelId"], training_seed=model["seed"], evaluation_seed=seed,
                evaluation_online_learning=False, total_evaluation_episodes=episodes * len(cohorts) * 3,
                caveat="Synthetic simulator results only. Response curves and reward are design assumptions. These are not evidence of human enjoyment, flow, learning, or improved gameplay.",
                methodology="Paired random seeds across policies within each cohort; held-out evaluation seed; no Q updates during evaluation. Normal-approximation 95% CIs describe simulated episode mean rewards.", results=rows)


def write_report(report: dict, model: dict) -> None:
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    with REPORT.with_suffix(".csv").open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=report["results"][0].keys())
        writer.writeheader()
        writer.writerows(report["results"])
    rows = ["# Synthetic policy evaluation", "", report["caveat"], "", report["methodology"], "",
            f"Model `{report['model_id']}` trained for {model['trainingEpisodes']:,} episodes / {model['trainingUpdates']:,} Q updates. Evaluation: {report['total_evaluation_episodes']:,} simulated episodes, seed {report['evaluation_seed']}.", "",
            "| Cohort | Policy | Deaths / episode | Mean tier (0–4) | Reward / window ±95% CI | Tier changes / episode |",
            "|---|---|---:|---:|---:|---:|"]
    for row in report["results"]:
        rows.append(f"| {row['cohort']} | {row['mode']} | {row['deaths_mean']:.2f} | {row['mean_tier_mean']:.2f} | {row['mean_reward_mean']:.3f} ± {row['mean_reward_95ci']:.3f} | {row['changes_mean']:.1f} |")
    rows += ["", "The reward weights controlled progress, survival, and some extra challenge. A policy can optimize this assumed score without improving a human player's experience. Live adaptation uses measured game telemetry and a persisted Q-table, but its real-world benefits require a separate consented, counterbalanced player study.", ""]
    REPORT.with_suffix(".md").write_text("\n".join(rows), encoding="utf-8")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--episodes", type=int, default=24000)
    parser.add_argument("--seed", type=int, default=73129)
    parser.add_argument("--evaluation-episodes", type=int, default=240)
    parser.add_argument("--replay", type=Path, nargs="*", default=[])
    args = parser.parse_args()
    if args.episodes < 1 or args.evaluation_episodes < 2:
        parser.error("Use at least 1 training and 2 evaluation episodes")
    model = train(args.episodes, args.seed)
    replay_jsonl(model, args.replay)
    serialized = json.dumps(model, indent=2) + "\n"
    for path in (DEFAULT_MODEL, UNITY_MODEL):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(serialized, encoding="utf-8")
    report = evaluate(model, args.evaluation_episodes)
    # Hash the exported bytes: text-mode output can use CRLF on Windows.
    report["model_sha256"] = hashlib.sha256(DEFAULT_MODEL.read_bytes()).hexdigest()
    write_report(report, model)
    print(json.dumps(dict(model=model["modelId"], training_updates=model["trainingUpdates"], sha256=report["model_sha256"], evaluation_episodes=report["total_evaluation_episodes"], report=str(REPORT)), indent=2))


if __name__ == "__main__":
    main()
