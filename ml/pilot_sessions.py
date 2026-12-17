"""Extract one row per campaign session from a folder of Unity telemetry exports."""
import argparse
import csv
import json
import math
from pathlib import Path
import sys

FIELDS = ("sessionId", "review", "gameVersion", "initialMode", "initialClass",
          "journeyStart", "onlineLearning", "modelId", "initialOnlineUpdates",
          "completed", "activeSeconds", "deathCount", "retryCount", "relayCount",
          "bossDefeated", "successfulShotCount", "shotCount")


def session_row(record):
    level = record["level"]
    if level["levelId"] != "SeveredCity-OpenWorld":
        return None
    flags = []
    if record.get("journeyStart") != "new":
        flags.append("continued" if record.get("journeyStart") == "continued" else "unknown start")
    for key in ("automated", "developerModified", "settingsChanged"):
        if record.get(key) is not False:
            flags.append(key if record.get(key) is True else "missing " + key)
    if record.get("initialMode") not in ("Static", "Rule based", "Q-learning"):
        flags.append("unknown condition")
    if not record.get("initialClass") or not record.get("gameVersion"):
        flags.append("missing class or version")
    if record.get("initialMode") == "Q-learning":
        if not record.get("modelId") or record.get("modelId") == "none":
            flags.append("missing model")
        if record.get("initialOnlineUpdates") != 0:
            flags.append("check prior learning")
    seconds = level["elapsedTime"]
    if not math.isfinite(seconds) or seconds <= 0:
        flags.append("no active play")
    row = {key: record.get(key) for key in FIELDS}
    for key in ("completed", "deathCount", "retryCount", "successfulShotCount", "shotCount"):
        row[key] = level[key]
    row.update(activeSeconds=seconds, review=" | ".join(flags) or "check against pilot log")
    return row


def collect(directory):
    # An autosave, ML snapshot and developer bundle can all describe the same run.
    latest = {}
    for path in sorted(directory.rglob("*.json")):
        try:
            record = json.loads(path.read_text(encoding="utf-8-sig"))
            if not isinstance(record, dict) or not {"sessionId", "level"} <= record.keys():
                continue
            key = record["sessionId"]
            if not isinstance(key, str) or not key:
                raise ValueError("missing session ID")
            stamp = record["exportedUtc"]
            if not isinstance(stamp, str) or not stamp:
                raise ValueError("missing export time")
            if key not in latest or stamp > latest[key]["exportedUtc"]:
                latest[key] = record
        except (ValueError, TypeError, KeyError) as error:
            raise ValueError(f"{path.name}: {error}") from error
    return [row for rec in latest.values() if (row := session_row(rec)) is not None]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="One pilot's telemetry folder or a collection of exported bundles")
    args = parser.parse_args()
    if not args.folder.is_dir():
        parser.error("expected an existing telemetry directory")
    try:
        rows = collect(args.folder)
    except (KeyError, TypeError, ValueError, OSError) as exc:
        parser.error(f"invalid telemetry: {exc}")
    if not rows:
        parser.error("no campaign session exports found")
    writer = csv.DictWriter(sys.stdout, fieldnames=FIELDS, lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
