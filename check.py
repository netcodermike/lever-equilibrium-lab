from pathlib import Path
from tempfile import TemporaryDirectory
import json
import subprocess
import sys

root = Path(__file__).resolve().parent
spec = json.loads((root / "check.json").read_text(encoding="utf-8"))
command = [sys.executable if item == "{python}" else item for item in spec["command"]]
result = subprocess.run([*command, "sample.json"], cwd=root, check=True, capture_output=True, text=True)
report = json.loads(result.stdout)
assert all(report[key] == value for key, value in spec["expected"].items()), report
invalid = subprocess.run([*command, "check.json"], cwd=root, capture_output=True, text=True)
assert invalid.returncode == 2 and invalid.stderr, "Malformed input was accepted"

def run_case(values, *, error=None):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "case.json"
        path.write_text(json.dumps(values), encoding="utf-8")
        result = subprocess.run([*command, str(path)], cwd=root, capture_output=True, text=True, timeout=30)
    if error is not None:
        assert result.returncode == 2 and error in result.stderr, result
        return None
    assert result.returncode == 0, result
    return json.loads(result.stdout)

directory = subprocess.run([*command, "."], cwd=root, capture_output=True, text=True, timeout=30)
assert directory.returncode == 2 and directory.stderr and "Unhandled exception" not in directory.stderr, directory

maximum = 79228162514264337593543950335
loads = [[1, maximum], [1, maximum], [1, -maximum]]
for order in (loads, loads[::-1]):
    result = run_case({"balanceArm": 1, "loads": order, "maxBalanceForce": maximum})
    assert result["netTorque"] == maximum and result["balanceForce"] == -maximum, result
    assert result["withinLimit"] and result["forceMargin"] == 0, result
result = run_case({"balanceArm": 2, "loads": [[3, 4]], "maxBalanceForce": 5})
assert not result["withinLimit"] and result["forceMargin"] == -1, result
run_case({"balanceArm": 1, "loads": [], "maxBalanceForce": -1}, error="nonnegative")

print("Sample, invalid input, and regression checks passed.")
