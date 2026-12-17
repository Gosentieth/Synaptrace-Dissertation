"""Portable reference implementation of the Unity difficulty model, standard library only."""
from __future__ import annotations

from dataclasses import asdict, dataclass
import math
import random

SCHEMA = "synaptrace.qlearning.v1"
TIERS, STATES, ACTIONS = 5, 90, 3
EASE, HOLD, CHALLENGE = 0, 1, 2


@dataclass
class Observation:
    deaths: int = 0
    hazardHits: int = 0
    progressCells: int = 0
    encountersCompleted: int = 0
    enemiesDefeated: int = 0
    successfulHits: int = 0
    activeCombatSeconds: float = 0.0
    windowSeconds: float = 20.0

    @property
    def engaged(self) -> bool:
        return self.activeCombatSeconds > 0 or self.encountersCompleted > 0 or self.enemiesDefeated > 0 or self.successfulHits > 0

    @property
    def progress(self) -> int:
        return 2 if self.encountersCompleted > 0 or self.enemiesDefeated > 0 or self.progressCells >= 3 or self.successfulHits >= 4 else int(self.progressCells > 0 or self.successfulHits > 0)


def encode(obs: Observation, tier: int) -> int:
    return ((min(2, max(0, obs.deaths)) * 3 + obs.progress) * 2 + int(obs.engaged)) * TIERS + max(0, min(4, tier))


def allowed(state: int, action: int) -> bool:
    if not 0 <= state < STATES or not 0 <= action < ACTIONS:
        return False
    tier, engaged, progress, deaths = state % 5, (state // 5) % 2, (state // 10) % 3, state // 30
    if action == HOLD:
        return True
    if not engaged:
        return False
    return tier > 0 if action == EASE else tier < 4 and deaths == 0 and progress == 2


def apply(tier: int, action: int) -> int:
    return max(0, min(4, tier + max(-1, min(1, action - 1))))


def reward(obs: Observation, tier: int, previous_action: int = HOLD) -> float:
    if not obs.engaged:
        return 0.0
    value = obs.progress * 0.6 + min(2, max(0, obs.encountersCompleted)) * 0.4
    value += min(3, max(0, obs.enemiesDefeated)) * 0.15
    value -= min(3, max(0, obs.deaths)) * 1.75 + min(3, max(0, obs.hazardHits)) * 0.15
    value += (max(0, min(4, tier)) - 2) * 0.18 if obs.progress > 0 else -0.4
    value -= 0.04 if previous_action != HOLD else 0
    return max(-5, min(5, value))


def rule_action(obs: Observation, tier: int) -> int:
    if not obs.engaged:
        return HOLD
    if (obs.deaths > 0 or obs.progress == 0) and tier > 0:
        return EASE
    if obs.progress == 2 and obs.deaths == 0 and tier < 4:
        return CHALLENGE
    return HOLD


def fresh_model(seed: int = 73129) -> dict:
    return dict(schema=SCHEMA, modelId="untrained", provenance="No training data", stateCount=STATES,
                actionCount=ACTIONS, seed=seed, trainingEpisodes=0, trainingUpdates=0, onlineUpdates=0,
                learningRate=0.08, discount=0.85, qValues=[0.0] * (STATES * ACTIONS), visits=[0] * (STATES * ACTIONS))


def validate(model: dict) -> bool:
    try:
        return (model["schema"] == SCHEMA and model["stateCount"] == STATES and model["actionCount"] == ACTIONS
                and len(model["qValues"]) == len(model["visits"]) == STATES * ACTIONS
                and 0 < model["learningRate"] <= 1 and 0 <= model["discount"] < 1
                and all(math.isfinite(q) and abs(q) <= 100 for q in model["qValues"])
                and all(type(v) is int and v >= 0 for v in model["visits"])
                and all(type(model[k]) is int and model[k] >= 0 for k in ("onlineUpdates", "trainingUpdates", "trainingEpisodes")))
    except (KeyError, TypeError, ValueError):
        return False


def select(model: dict, state: int, epsilon: float = 0, rng: random.Random | None = None) -> int:
    if not 0 <= state < STATES:
        raise ValueError("Invalid state")
    available = [a for a in range(ACTIONS) if allowed(state, a)]
    if rng is not None and epsilon > 0 and rng.random() < min(1, epsilon):
        return rng.choice(available)
    best = HOLD
    for a in available:
        if model["qValues"][state * ACTIONS + a] > model["qValues"][state * ACTIONS + best] + 0.000001:
            best = a
    return best


def learn(model: dict, state: int, action: int, value: float, next_state: int, terminal: bool = False) -> None:
    if not allowed(state, action) or not 0 <= next_state < STATES or not math.isfinite(value):
        raise ValueError("Invalid transition")
    i = state * ACTIONS + action
    target = max(-5, min(5, value))
    if not terminal:
        target += model["discount"] * model["qValues"][next_state * ACTIONS + select(model, next_state)]
    model["qValues"][i] += model["learningRate"] * (target - model["qValues"][i])
    model["visits"][i] += 1
    model["onlineUpdates"] += 1


class SimulatedPlayer:
    """Assumed player response curve; deliberately not a fit to human measurements.

    Common random numbers keep policy comparisons paired. Every call consumes exactly
    eight uniform draws regardless of outcome or selected policy.
    """

    def __init__(self, skill: float, seed: int, drift: float = 0.0):
        self.skill, self.rng, self.drift, self.step = skill, random.Random(seed), drift, 0

    def observe(self, tier: int) -> Observation:
        draws = [self.rng.random() for _ in range(8)]
        self.step += 1
        if draws[0] < 0.12:
            return Observation(progressCells=int(draws[1] * 4))
        skill = max(0.03, min(0.98, self.skill + self.drift * self.step + (draws[1] - 0.5) * 0.16))
        demand = 0.12 + tier * 0.18
        fail_probability = 0.025 + 0.80 / (1 + math.exp((skill - demand + 0.16) * 9))
        deaths = int(draws[2] < fail_probability) + int(draws[3] < fail_probability * 0.30)
        progress = 0 if deaths >= 2 else (3 if draws[4] < max(0.10, 0.93 - fail_probability - deaths * 0.2) else int(draws[5] * 3))
        completed = int(progress >= 3 and draws[6] < 0.20)
        defeated = int(progress >= 3 and draws[7] < 0.60)
        return Observation(deaths=deaths, hazardHits=int(deaths > 0 and draws[5] < 0.10), progressCells=progress,
                           encountersCompleted=completed, enemiesDefeated=defeated, activeCombatSeconds=12 + draws[6] * 8)
