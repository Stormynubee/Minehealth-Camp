# Build Minehealth Camp

[Overview](../../README.md) · [Pair devices](SYNC.md) · [Release notes](../../CHANGELOG.md)

## Shared client

Use Node.js 22, npm and Python 3.12. Run the following from the repository root.

```sh
cd camp
npm ci
npm run build
python -m http.server 4173 --bind 127.0.0.1 --directory web
```

Open [the local preview](http://127.0.0.1:4173). The preview serves the same bundle as the native hosts. Use a stable port to keep the same browser storage. Stop the server with Ctrl+C before packaging. No MongoDB account, AI token or cloud server is needed.

The remaining commands start in `camp/`. Rebuild the shared client after changing React sources, themes, the sample calendar or cloud settings. Native build scripts package the current contents of `web/`. Start from a clean checkout and keep private files out of that directory.

## Windows

Build on Windows x64 with PowerShell 7, the .NET Framework 4.8 compiler and the Microsoft WebView2 SDK. Install the Edge WebView2 Runtime on the machine running the app. Extract the Microsoft.Web.WebView2 NuGet package into a local SDK directory. The tested SDK layout is version 1.0.3485.44.

```powershell
$sdk = Read-Host 'Path to extracted Microsoft.Web.WebView2 package'
$managed = Join-Path $sdk 'lib/net462'
$loader = Join-Path $sdk 'runtimes/win-x64/native/WebView2Loader.dll'
./windows/build.ps1 -Sdk $managed -Loader $loader
```

Open `artifacts/Minehealth-3.7.1.exe` at the repository root. Closing the window keeps reminders running in the tray. Choose **Quit** there before replacing the executable. Windows builds are unsigned. The app must be running and the PC awake for desktop alerts.

## Android

Use JDK 17, Android SDK platform 35, build tools 35.0.0 and PowerShell on Windows. Ensure the JDK tools are on PATH. Change the SDK path if necessary.

### Community 3.7.3

From `camp/`, prepare an isolated build directory. Use a fresh destination for each build to avoid stale Java classes. Use Python 3.10 or newer, Node.js and the Android tools above. Set `CAMP_SIGNING_DIR` to your existing signing directory for updates.

```powershell
python android/prepare_compat.py ../compat373/camp
Set-Location ../compat373/camp
npm ci
npm run build
./android/build.ps1
```

The signed APK is written to `compat373/artifacts/Minehealth-Community-3.7.3.apk`. This variant excludes the Accessibility service, automatic Shorts blocking and timed social interruptions. Check the final manifest before distribution.

### Earlier 3.7.2 build with Accessibility

From the original `camp/` directory after building the web client, run the following command. Google Play Protect can block installation of this variant.

```powershell
./android/build.ps1 -Sdk "$HOME/AppData/Local/Android/Sdk"
```

The build verifies its APK and writes `artifacts/Minehealth-3.7.2.apk`. It targets Android 15 and runs on Android 8 or newer with a current Android System WebView. Android scheduling uses AlarmManager. Check notification and exact alarm access, then test a reminder a few minutes ahead with the screen locked. Verify snooze and dismiss.

> [!IMPORTANT]
> The first local build creates a signing store under `MinehealthSigning/` and protects its password for the Windows account. Keep that directory private and backed up. A different key cannot update an existing installation in place. Export data before changing builds. Do not uninstall an existing app to resolve a signing mismatch without a verified backup.

## Floating Miso

The companion requires Windows x64, WPF, the .NET Framework and the same WebView2 SDK and runtime as Camp. Run `npm run build` in `camp` first to generate the standalone room bundle. Run the build in a child shell so your working folder stays unchanged.

```powershell
pwsh -NoProfile -File ./companion/build.ps1 -Sdk $managed -Loader $loader
```

Open `artifacts/Miso-3.7.0.exe` alongside Camp. Quit older Miso processes first. The tray icon keeps study tools available while the cat visits Android. The companion can run its own timer or follow a Minehealth or Together round. Its optional coach is configured separately. In the companion self-test, CoachTests.cs advances a synthetic clock through 30-minute windows, app changes, idle periods, study corrections and goal timing. The coach, question, reasons and goal images in qa use local fixtures. The tests make no model requests. To verify a live connection, use the test button in Settings with a configured account. A live test may use credits.

## Command Code

The floating Windows app has a **Chat** tab. Its **Settings** tab accepts a Command Code provider key and stores it using Windows user protection. An override takes precedence over the COMMANDCODE_API_KEY or CMD_API_KEY environment variable. Never enter the key in a message. **Test model and send a tiny check** uses the selected provider account and can consume credits. If V4.1 Flash is unavailable, select V4 Flash and retry. The app does not switch models by itself.

Windows gives a chat reply up to 90 seconds. The client retries a failed connection once and can repeat an interrupted model list read. If a submitted chat loses its reply, Miso offers **Edit question** and **Retry online**. A manual retry can use credits. Finish or clear any draft first. Offline replies stay out of provider history.

Daily numbers are optional. Open **Camp → My goals → Choose daily goals**, preview the numbers, enable sharing, then save. Keep Minehealth running and unlocked. When you send a message, Miso can read the latest local summary. The 20 integers cover four actuals and goals, focus minutes, open tasks, habits, reminders, minutes by practice, streak, level and XP. The summary omits names, titles, calendar text, notes, medication details, messages and codes. The plan and preferences switch in Miso is separate. Test calls and automatic pep talks omit both.

Uncheck and save to stop attaching numbers to future chats. Switching data permissions starts a new provider conversation on the next message. It cannot recall previous messages. The offline helper in the main app works separately.

The optional device password gates the interface on launch. It stays on this device and is excluded from private sync and backups. It does not encrypt the local database or replace the separate journal password. There is no reset service. Keep a secure backup and sign in separately on each device.

## Test the client

```sh
python -m pip install playwright==1.58.0
python -m playwright install chromium
python check.py
```

Leave both cloud settings files at their checked-in defaults when running the suite. The Together test simulates a host, a guest and a phone. It covers invitations, offline edits, stale commands, consent, leaf replies and disconnect. The suite uses temporary profiles, loopback servers and a simulated Supabase endpoint. It checks task persistence, alarms, journal locking, backup round trips, timer transitions, relay conflicts, offline merges, Miso’s return trip and four viewport widths. It writes screenshots one directory above `camp/`. Set `CHROME` to a Chromium executable to use an existing installation.

For the native Windows Wi-Fi test, reuse the SDK variables above.

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /main:Wifi /out:..\Wifi.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/r:$managed\Microsoft.Web.WebView2.Core.dll" "/r:$managed\Microsoft.Web.WebView2.WinForms.dll" /r:System.Security.dll tests\Wifi.cs windows\App.cs windows\ForestBus.cs windows\ForestGuard.cs windows\Guard.cs
python tests/wifi.py
```

The loopback test uses the real Windows relay with simulated browser bridges. Test on physical hardware before relying on background notification delivery or network behavior. For the companion self-test, run the compiled pet with `--self-test` from `camp/companion/` and inspect `qa/result.txt`.

## Adapt the demo

- `node sample.cjs YYYY-MM-DD` rebuilds the 22-day calendar. Keep the default dates when running the bundled fixtures.
- `src/plan.json` is shared with the Windows companion at build time. Times are minutes from midnight in India Standard Time.
- `src/face.css` contains the Campfire display font. Its optional generator uses Python fontTools and Brotli.
- `web/NOTICES.txt` contains dependency notices. The main branch excludes generated bundles, installed packages, signing stores and test profiles.

## Boss Trail local packages

The Windows ZIP uses the standard host build renamed to `Minehealth-Boss-Trail.exe` alongside Miso. Run the host with `--check --check-battle` in a writable test folder to exercise a battle in a fresh WebView2 profile.

The standalone Android build uses the Community preparation procedure above. In the generated staging directory only, set the manifest package to `org.minehealth.bosstrail`, the application label to `Minehealth Boss Trail` and the version name to `3.7.3-bosstrail`. Keep the fully qualified activity, service and receiver class names unchanged. The first package uses version code 30703. Increment it for updates.

Before running the staged Android build script, set `$env:CAMP_SIGNING_DIR = "$env:LOCALAPPDATA\MinehealthBossSigning"` under the same Windows account. Preserve that private directory for updates. Never include it in a distribution or commit. The standalone package installs alongside Community and has separate local storage.

## Private study schedules

In Focus → Schedule → Load study plan, import a JSON array of up to 90 days in ascending IST date order (maximum 512,000 bytes). Use the bundled plan format with unique entry IDs starting with `custom-`. Include a subject name in the day's optional `exam` field and an entry of kind `exam` ending at dismissal for the Boards countdown. The import is stored under `config/studyPlan` and travels with personal sync and backups. Reusing a slot ID preserves its check mark. Use fresh IDs for a new start. Restoring the bundled calendar preserves past ticks. Standalone Miso uses its bundled schedule unless a private `lecture-plan.json` is present.

The Windows host and Miso can also read a private `lecture-plan.json` from `%LOCALAPPDATA%\MinehealthCamp\` in the same format (maximum 512,000 bytes). Never commit it or add it to a release package. Windows sends the plan to the web client once entered; Miso loads it at startup. Entries whose IDs start with `custom-lecture-` activate the lecture-first card. Miso also recognizes other custom study blocks for water reminders. Teaching blocks can add `phase` (`learn`, `paper` or `repair`) and a `questions` array of Board question IDs. The first private plan also sets personal timers to 120 minutes of work and 20 minutes of rest. Exams leave the water cue silent. Chat, emotes and meows remain available at all times on every paired device.

Run `python3 tests/study_plan.py` after building to check import, rejection, persistence, exam rollover and restoration. Run `python3 tests/lectures.py` to check the lecture flow, break boundaries, private import and starter clock at phone and desktop widths.
