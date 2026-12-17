"""Compile the actual Unity policy source with a installed .NET SDK, without Unity."""
from dataclasses import asdict
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from policy import Observation, encode, reward, rule_action, select
from train import ROOT

model_path = ROOT / "ml/models/difficulty-policy.json"
model = json.loads(model_path.read_text())
vectors = []
for deaths in range(3):
    for progress in (0, 1, 3):
        for engagement in (0, 20):
            for tier in range(5):
                observation = Observation(deaths=deaths, progressCells=progress, activeCombatSeconds=engagement)
                state = encode(observation, tier)
                vectors.append(dict(observation=asdict(observation), tier=tier, state=state, action=select(model, state), reward=reward(observation, tier), rule_action=rule_action(observation, tier)))
for hits in (1, 4, 12):
    for tier in range(5):
        observation = Observation(successfulHits=hits)
        state = encode(observation, tier)
        vectors.append(dict(observation=asdict(observation), tier=tier, state=state, action=select(model, state), reward=reward(observation, tier), rule_action=rule_action(observation, tier)))
with tempfile.TemporaryDirectory(prefix="synaptrace-policy-tests-") as folder:
    directory = Path(folder)
    sdk = subprocess.check_output(["dotnet", "--version"], text=True).strip().split(".")[0]
    (directory / "PolicyTests.csproj").write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net{sdk}.0</TargetFramework><EnableDefaultCompileItems>true</EnableDefaultCompileItems></PropertyGroup></Project>')
    (directory / "NuGet.Config").write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    shutil.copyfile(ROOT / "game/Synaptrace/Assets/Scripts/AI/TabularDifficultyPolicy.cs", directory / "TabularDifficultyPolicy.cs")
    shutil.copyfile(Path(__file__).with_name("PolicyRuntimeTests.cs"), directory / "Program.cs")
    vector_path = directory / "vectors.json"
    vector_path.write_text(json.dumps(vectors))
    result = subprocess.run(["dotnet", "run", "--project", str(directory / "PolicyTests.csproj"), "--configuration", "Release", "--", str(model_path), str(vector_path)], text=True, capture_output=True)
    print(result.stdout, end="")
    if result.returncode:
        print(result.stderr, file=sys.stderr)
        raise SystemExit(result.returncode)
    summary = json.loads(next(line for line in reversed(result.stdout.splitlines()) if line.startswith("{")))
    (ROOT / "ml/experiments/csharp-test-results.json").write_text(json.dumps(summary, indent=2) + "\n")
