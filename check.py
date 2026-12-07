"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0, summary=False):
    arguments = [*COMMAND, str(path)]
    if summary:
        arguments.append("--summary")
    result = subprocess.run(arguments, cwd=ROOT, text=True, encoding="utf-8", capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    if summary:
        return result.stdout.strip()
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
summary = run(ROOT / "sample.json", summary=True)
assert variant({}, 2), "Expected a clear error for missing input fields"

mailers, boxes, empty = report["batches"]
assert report["totalOutside"] == 2
assert (mailers["minimumGrams"], mailers["maximumGrams"], mailers["spreadGrams"], mailers["meanGrams"]) == (27.8, 32.25, 4.45, 29.8875)
assert [(entry["id"], entry["deltaGrams"]) for entry in mailers["outside"]] == [("PM-03", 2.25), ("PM-04", -2.2)]
assert boxes["outside"] == [] and boxes["spreadGrams"] == 3
assert empty["spreadGrams"] is None and empty["meanGrams"] is None
assert "PM-03" in summary and "No measurements" in summary
batch = sample["batches"][0]
assert variant({"batches": [{**batch, "allowanceGrams": 0}]})["totalOutside"] == 3
assert "nonnegative" in variant({"batches": [{**batch, "expectedGrams": -1}]}, 2)
assert "repeats" in variant({"batches": [{**batch, "readings": batch["readings"] * 2}]}, 2)
assert "Duplicate" in variant({"batches": [batch, batch]}, 2)
print("Sample, edge case and invalid input checks passed.")
