"""Run the platform-independent Camp checks from this directory after npm run build."""
from pathlib import Path
from subprocess import run
import sys

if __name__ == "__main__":
    root = Path(__file__).resolve().parent
    if not (root / "web/app.js").is_file():
        raise SystemExit("Build the web client with npm run build first.")
    for name in ["relay_test", "lake", "feedback", "ui", "timer", "paired", "together", "sync", "visual"]:
        print(f"Checking {name}", flush=True)
        run([sys.executable, "-B", "-u", f"tests/{name}.py"], cwd=root, check=True)
