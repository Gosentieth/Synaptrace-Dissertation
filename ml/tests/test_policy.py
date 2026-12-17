import copy
import json
from pathlib import Path
import random
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from policy import Observation, STATES, ACTIONS, EASE, HOLD, CHALLENGE, allowed, apply, encode, fresh_model, learn, reward, rule_action, select, validate
from train import ROOT, train, evaluate, replay_jsonl


class PolicyTests(unittest.TestCase):
    def test_all_encoded_states_are_unique_and_bounded(self):
        states = {encode(Observation(deaths=d, progressCells=p, activeCombatSeconds=e), t)
                  for d in range(3) for p in (0, 1, 3) for e in (0, 1) for t in range(5)}
        self.assertEqual(states, set(range(STATES)))

    def test_action_safety_is_exhaustive(self):
        rng = random.Random(8)
        model = fresh_model()
        model["qValues"] = [rng.uniform(-10, 10) for _ in range(STATES * ACTIONS)]
        for state in range(STATES):
            for epsilon in (0, 1):
                action = select(model, state, epsilon, rng)
                self.assertTrue(allowed(state, action))
                self.assertLessEqual(abs(apply(state % 5, action) - state % 5), 1)
                if state // 30 > 0:
                    self.assertNotEqual(action, CHALLENGE)
                if (state // 5) % 2 == 0:
                    self.assertEqual(action, HOLD)

    def test_invalid_models_are_rejected(self):
        for field, value in (("schema", "v99"), ("qValues", [0]), ("discount", 1), ("learningRate", float("nan")), ("onlineUpdates", -1)):
            model = fresh_model()
            model[field] = value
            self.assertFalse(validate(model), field)
        for bad in (float("nan"), float("inf"), 1000):
            model = fresh_model()
            model["qValues"][3] = bad
            self.assertFalse(validate(model))

    def test_terminal_transition_does_not_bootstrap(self):
        model = fresh_model()
        obs = Observation(progressCells=3, activeCombatSeconds=20)
        state = encode(obs, 2)
        model["qValues"][state * 3 + HOLD] = 10
        learn(model, state, HOLD, 1, state, True)
        self.assertAlmostEqual(model["qValues"][state * 3 + HOLD], 9.28)
        self.assertEqual(model["onlineUpdates"], 1)
        self.assertEqual(model["visits"][state * 3 + HOLD], 1)

    def test_death_feedback_is_negative_and_idle_is_neutral(self):
        self.assertLess(reward(Observation(deaths=2, activeCombatSeconds=20), 2), 0)
        self.assertEqual(reward(Observation(deaths=2, progressCells=3), 4), 0)
        self.assertEqual(rule_action(Observation(), 4), HOLD)
        self.assertEqual(rule_action(Observation(deaths=1, activeCombatSeconds=1), 4), EASE)

    def test_training_is_reproducible_and_nontrivial(self):
        first = train(80, 42, 12)
        second = train(80, 42, 12)
        self.assertEqual(first, second)
        self.assertTrue(validate(first))
        self.assertGreater(first["trainingUpdates"], 100)
        self.assertTrue(any(abs(q) > 0.1 for q in first["qValues"]))

    def test_evaluation_does_not_train_or_mutate_model(self):
        model = train(8, 41, 8)
        original = copy.deepcopy(model)
        report = evaluate(model, episodes=2, steps=6)
        self.assertEqual(model, original)
        self.assertEqual(len(report["results"]), 15)
        self.assertFalse(report["evaluation_online_learning"])

    def test_exported_model_and_unity_resource_match(self):
        path = ROOT / "ml/models/difficulty-policy.json"
        resource = ROOT / "game/Synaptrace/Assets/Resources/Synaptrace/ML/difficulty-policy.json"
        self.assertEqual(path.read_bytes(), resource.read_bytes())
        self.assertTrue(validate(json.loads(path.read_text())))

    def test_replay_excludes_developer_overrides_and_class_boundaries(self):
        state = encode(Observation(progressCells=3, activeCombatSeconds=20), 2)
        def record(role="Vanguard", modified=False):
            return dict(operation="decision", mode="Q-learning", sessionId="a", state=state,
                        action=HOLD, reward=1, operatorClass=role, developerModified=modified)
        rows = [record(), record(), record(modified=True), record(modified=True),
                record("Strider"), record("Engineer"), record("Engineer")]
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "session.jsonl"
            path.write_text("\n".join(json.dumps(row) for row in rows))
            self.assertEqual(replay_jsonl(fresh_model(), [path]), 2)

    def test_replay_respects_idle_mode_and_session_boundaries(self):
        state = encode(Observation(progressCells=3, activeCombatSeconds=20), 2)
        def record(operation="decision", mode="Q-learning", session="a"):
            return dict(operation=operation, mode=mode, sessionId=session, state=state, action=HOLD, reward=1)
        rows = [record(), record(), record("idle-window"), record(), record(mode="Static"), record(), record(session="b"), record("episode-complete", session="b")]
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "session.jsonl"
            path.write_text("\n".join(json.dumps(row) for row in rows))
            model = fresh_model()
            self.assertEqual(replay_jsonl(model, [path]), 2)
            self.assertEqual(model["trainingUpdates"], 2)


if __name__ == "__main__":
    unittest.main(verbosity=2)
