import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from pilot_sessions import collect, session_row


class PilotSessions(unittest.TestCase):
    def setUp(self):
        self.run = dict(sessionId="one", exportedUtc="2026-01-01T10:00:00Z",
                        gameVersion="preview", initialClass="VANGUARD", initialMode="Static",
                        automated=False, developerModified=False, settingsChanged=False,
                        journeyStart="new", level=dict(levelId="SeveredCity-OpenWorld",
                        elapsedTime=70, completed=False, deathCount=2, retryCount=2,
                        successfulShotCount=1, shotCount=2))

    def test_latest_duplicate_wins_and_incomplete_runs_are_retained(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            (folder / "before.json").write_text(json.dumps(self.run))
            self.run.update(exportedUtc="2026-01-01T10:01:00Z", developerModified=True)
            (folder / "after.json").write_text(json.dumps(self.run))
            (folder / "manifest.json").write_text("{}")
            rows = collect(folder)
            self.assertEqual(len(rows), 1)
            self.assertFalse(rows[0]["completed"])
            self.assertEqual(rows[0]["review"], "developerModified")

    def test_mixed_or_legacy_sessions_are_flagged(self):
        self.run.update(journeyStart="continued", settingsChanged=True, automated=True)
        del self.run["initialMode"]
        self.assertEqual(session_row(self.run)["review"],
                         "continued | automated | settingsChanged | unknown condition")

    def test_prior_learning_is_visible(self):
        self.run.update(initialMode="Q-learning", initialOnlineUpdates=5, modelId="trained")
        self.assertIn("prior learning", session_row(self.run)["review"])
