"""Prepare the Android 3.7.3 Community edition in a fresh directory."""
from pathlib import Path
import json
import re
import shutil
import sys

root = Path(__file__).resolve().parents[1]
out = Path(sys.argv[1]).resolve()
if out.is_relative_to(root) or out.exists():
    raise SystemExit("Choose a new directory outside camp.")
for name in ("cloud.json", "duoConfig.json"):
    config = json.loads((root / "src" / name).read_text("utf8"))
    if config.get("url") or config.get("publishableKey"):
        raise SystemExit("Use the unconfigured Community checkout.")
for folder in ("android", "web", "src"):
    shutil.copytree(root / folder, out / folder, ignore=shutil.ignore_patterns(
        "ShortsGuard.java", "ShortsRules.java", "shorts_service.xml",
        "guard.xml", "app.js", "app.js.LICENSE.txt"))
for name in ("build.cjs", "package.json", "package-lock.json", ".npmrc"):
    shutil.copyfile(root / name, out / name)


def replace(name, pattern, replacement):
    f = out / name
    text, count = re.subn(pattern, lambda _: replacement, f.read_text("utf8"))
    if not count:
        raise RuntimeError(f"Expected pattern missing in {name}: {pattern}")
    f.write_text(text, "utf8")


(out / "android/res/values/colors.xml").write_text(
    '<resources><color name="night">#10223C</color></resources>', "utf8")
manifest = "android/AndroidManifest.xml"
replace(manifest, r'(?s)<service android:name="org.minehealth.camp.ShortsGuard".*?</service>', '')
replace(manifest, '30702', '30703')
replace(manifest, r'3\.7\.2', '3.7.3')
replace("android/Camp.java", r'(?s) void reviewGuard\(\).*?(?= void handle\()', '')
replace("android/Camp.java", r'(?m)^ case "board-.*$', '')
replace("android/build.ps1", r' android/Shorts(Rules|Guard)\.java', '')
replace("android/build.ps1", r'Minehealth-3\.7\.2\.apk', 'Minehealth-Community-3.7.3.apk')
replace("src/BoardTools.jsx", r'(?s)export function GuardPanel.*?(?=export function SessionOptions)', """export function GuardPanel(){
 return <div className="bTools">
 <h3>Quiet your feed</h3>
 <p>In YouTube, open You → Settings → Time management → Shorts feed limit. Choose zero minutes for a reminder as soon as you open Shorts.</p>
 <div className="bInfo">You can dismiss this reminder. This edition does not inspect your screen, close Shorts or interrupt other apps with questions.</div>
 <h3>Focus with Miso</h3>
 <p>Start a focus session and open Distraction settings to enable optional reminders. Usage access can identify the foreground app, but cannot distinguish Shorts from a lesson.</p>
 <a href="#Focus" className="bAction">Open focus timer</a>
 </div>
}
""")
replace("src/Boards.jsx", r"""<button onClick=\{\(\)=>open\('guard'\).*?</button>""",
        """<button onClick={()=>open('guard')}><Shield size={17}/> Limits</button>""")
replace("src/Boards.jsx", r'<b>\{blocked\}</b>blocks\*', '<b>{goal}</b>target')
replace("src/Boards.jsx", r'\*Shorts counted once.*?(?=</small>)', 'Each correct answer removes one HP.')
replace("src/boardState.js", r'(?s)let processing=.*', 'export function boardNative(){}\n')
replace("src/boardState.js", r'export const signal=.*', 'export const signal=()=>null')
replace("src/boardState.js", r'export const guard=.*', 'export const guard=()=>({})')
replace("src/boardState.js", r"if\(phone\)send\('board-config'.*", '')
replace("src/Expedition.jsx", 'Questions, corrections and Shorts guard', 'Questions, corrections and feed limits')
for name in [manifest, "android/Camp.java", "android/build.ps1"]:
    if re.search("accessibility|ShortsGuard", (out / name).read_text("utf8"), re.I):
        raise RuntimeError(f"Unexpected guard reference in {name}")
