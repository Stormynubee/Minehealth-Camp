"""Run the platform-independent Camp checks from this directory after npm run build."""
from pathlib import Path
from subprocess import run
import sys

if __name__ == "__main__":
    root = Path(__file__).resolve().parent
    if not (root / "web/app.js").is_file():
        raise SystemExit("Build the web client with npm run build first.")
    run(["node", "tests/board_engine.mjs"], cwd=root, check=True)
    run(["node", "tests/timetable.mjs"], cwd=root, check=True)
    run(["node", "tests/battleStudy.mjs"], cwd=root, check=True)
    run(["node", "tests/first_steps.mjs"], cwd=root, check=True)
    run(["node", "tests/pcm_paper.mjs"], cwd=root, check=True)
    run(["node", "tests/moonpeek.mjs"], cwd=root, check=True)
    for name in ["release_source", "auto_update", "room_config", "store_cache", "device_updates", "moonpeek", "chat_history", "study_plan", "timetable", "lectures", "preboard", "qr", "battle", "practice", "practice_path", "board_ui", "time37", "relay_test", "lake", "feedback", "ui", "timer", "paired", "together", "sync", "visual"]:
        print(f"Checking {name}", flush=True)
        run([sys.executable, "-B", "-u", f"tests/{name}.py"], cwd=root, check=True)
