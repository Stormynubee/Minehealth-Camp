# Boss Trail app updates

The personal Windows and Android shells include a pinned verifier and an offline copy of Camp. Public Community builds remain unconfigured. The update feed is independent of pairing and sync. Boss Trail staging requires the camp_boss_sync project with the camp_duo and camp_pocket functions installed. For build 7 and later, apply server/android_host.sql after server/pocket.sql and then server/room_devices.sql, skipping previously applied migrations. Run tests/android_host.sql in the SQL editor. The staging script selects only the project URL, publishable key and sync table from the build settings. The same Windows release supports the provisioned host and an invited guest. Keep all device credentials out of the release. Checks contact raw.githubusercontent.com on startup, when connectivity returns and every 30 seconds while visible. A foreground event also checks if due. The web loader downloads the bundle for its platform.

Windows and Android 3.7.32 bundle web build 19. The home prompt and Miso’s pet arrow show both versions before a manual update. Later defers idle installation by ten minutes. Older clients retain their embedded updater until the native upgrade. Install the native APK for star notifications, emoji art, meow playback and Android Back handling. The web client applies a verified pending build after 30 seconds without interaction, with guards for drafts, sessions and questions. A native update takes priority when ready. Manual checks request a fresh manifest. If a web package fails verification or cannot be downloaded, the loader checks for a newer signed manifest once. Staging runs both the loader tests and the native status UI tests. To simulate inconsistent CDN caches, run `python3 -B camp/tests/updates.py "$STAGE" --previous "$OLD_STAGE"` using an older signed stage.

For a combined release, attach both **Minehealth-Boss-Trail-Windows-x64.zip** and **Minehealth-Boss-Trail.apk** to the same latest release. Preserve both filenames on subsequent latest releases. Verify both public downloads against the published SHA-256 checksums.

## Source and release order

Review and commit the app changes on main before staging. Keep the Camp directory clean. The web stage records the commit in `source.sha`, and native preparation carries it into the native build directory. Rebuild if the commit changes. The publisher automatically pushes that exact commit to GitHub main and verifies it before advancing the feed. Each feed commit records the source SHA. A rejected push stops publication. If the feed fails afterward, main may already contain the new source.

## Publish a change

Use this for changes bundled into app.js, including React screens, bundled CSS and question data. Keep the existing native bridge and storage formats compatible with earlier shells. New assets outside the bundle, native code, loader changes, Miso and permission changes require a native release. Editing source alone does not release it.

From the repository root in WSL with Node, installed Camp dependencies, Python with Playwright Chromium and authenticated GitHub CLI, choose a revision above both published channels. For example, after build 1 run the following for build 2.

```sh
bash camp/updates/stage.sh 2 "/mnt/c/Users/storm/AppData/Local/MinehealthCamp/Internet-build-cloud.json"
# Set stage to the path printed above. Check the build and tests before publishing.
python3 camp/updates/publish.py "$stage"
python3 camp/tests/updates.py "$stage" --live
```

The web publisher replaces only the four web feed files in the camp-updates branch. It rejects reused revisions and concurrent branch changes. Only the original branch creation uses --initial. Publishing an earlier working bundle with a higher revision rolls back a defective release. A release that fails to mount is skipped on restart and the embedded build runs until a newer release is available.

Keep ~/.local/share/minehealth-updates/signing.json private and backed up securely. The original one-time release.cjs init generated this file. A different signing key requires new shells. The public manifests sign the platform, revision and encrypted bundle digest with RSA-PSS. The AES key ships in both apps, so treat everything in the bundle as public. Never include pairing codes, service credentials or personal data.

## Native releases

Camp 3.7.32 and Miso 3.7.32–3.7.36 check every 30 seconds, including in the tray. Camp and Miso 3.7.31 check both installed channels every minute while running. Versions 3.7.29 and 3.7.30 check both installed channels at launch and every five minutes, including in the tray. Versions 3.7.19–3.7.28 check their own channel every 15 minutes. Versions 3.7.10 through 3.7.18 use an hourly interval. The original executables remain launchers for verified copies under %LOCALAPPDATA%\MinehealthCamp\native. Through 3.7.16, fully quit and reopen once to switch builds. Starting with 3.7.17, idle apps start their signed replacement and close. The replacement waits up to 30 seconds before acquiring the single-instance mutex. Run the isolated Windows process test with PowerShell from the native directory using `./test-handoff.ps1`. If a signed native build itself fails to start, close the app and move the affected channel folder aside to run the bundled copy. Preserve the rest of MinehealthCamp.

Android 3.7.32 checks after 30 seconds in the foreground, beginning at launch. It checks for a newer signed package before offering a cached download on startup. Android 3.7.31 checks every minute while in the foreground. Android 3.7.29 checks every five minutes while Camp has focus. Android 3.7.19 checks every 15 minutes. If a check came due in the background, it runs when Camp regains focus. Starting with 3.7.17 an automatic download waits for the idle signal before installing in the foreground. A private replacement broadcast attempts to restore the app for two minutes after a requested install of that precise version. Android may require the user to tap the notification or open Camp. Android controls permission and installation confirmation. The updater accepts only a higher version of the same package signed by the installed certificate. The Android package signing key and the feed signing key must both be retained.

Use a fresh prepared web stage with the current web revision embedded. From the repository root in WSL set STAGE to that directory, DEST to a fresh Windows-accessible build directory, VERSION to the next Android version code and SDK and LOADER to absolute Windows paths for the WebView2 net462 directory and x64 loader. Use the same native revision for all three channels.

```sh
node camp/updates/native/build.cjs prepare "$STAGE" "$DEST" "$VERSION"
cp camp/updates/native/{build.ps1,test.ps1,TestFeed.cs,TestFeed.java} "$DEST"
(cd "$DEST" && powershell.exe -NoProfile -File build.ps1 -Sdk "$SDK" -Loader "$LOADER")
node camp/updates/native/build.cjs pack "$STAGE" "$DEST" "$VERSION"
(cd "$DEST" && powershell.exe -NoProfile -File test.ps1)
# For a new web build and three new native packages, after testing
python3 camp/updates/publish.py "$DEST" --combined "$STAGE"
```

For a combined release, skip the standalone web publish step. Use the command above once to advance both web feeds and all three native feeds in one fast-forward commit. Both source markers must match main. The publisher compares the staged web bundles and loaders with the native preparation directories. Versions must strictly increase and match across their respective channels. Test against the live feed with `python3 camp/tests/updates.py "$STAGE" --live` and run both native feed tests. For a native-only release with the web build already published, use `python3 camp/updates/publish.py "$DEST" --native`.

The signed metadata binds platform, version and both encrypted and decrypted SHA-256 hashes. The native client verifies the signature and ciphertext before decryption. Native and web releases share one branch and preserve each other's files. A full native publication replaces all three native channels. A targeted publication preserves the other channels. A native release includes the current web updater, so keep its embedded web version consistent with the corresponding published web build.

### Windows only

For a Windows-only release, prepare a fresh destination as above, run windows/build.ps1 with the SDK and loader from pc/camp, then run the resulting Camp executable with --check --check-battle in pc/artifacts. Run `node camp/updates/native/build.cjs pack-windows "$STAGE" "$DEST" "$VERSION"`. Compile TestFeed.cs with the staged windows/NativeUpdate.cs and run TestFeed.exe windows pc/artifacts/Minehealth-3.7.1.exe from the destination. Publish with `python3 camp/updates/publish.py "$DEST" --windows-native`. Verify the live hash, distribute the tested executable in the Windows ZIP and mark the Windows release as non-latest to preserve the Android fallback link.

### Miso only

For the one-question handoff, publish and verify web build 22 on Windows and Android before Miso 3.7.34. The existing Windows shell forwards the practice command to the running web client. Clients still on an older bundle must apply the web update before the shortcut works. Check the companion self-test and run the web practice test with the simulated Windows bridge.

Use a fresh web stage with the current web revision and run native preparation with a higher Miso version. In the prepared pc/camp/companion directory run build.ps1 with -Sdk and -Loader as for Windows, then the generated Miso executable with --self-test. Check qa/result.txt. Run `node camp/updates/native/build.cjs pack-miso "$STAGE" "$DEST" "$VERSION"`, compile TestFeed.cs with the prepared companion/NativeUpdate.cs and run TestFeed.exe miso pc/artifacts/Miso-3.7.0.exe. Publish via `python3 camp/updates/publish.py "$DEST" --miso-native` and verify the manifest and downloaded payload.

### Windows and Miso together

Prepare a single source revision as above. Build Windows and run its checks. In the prepared pc/camp/companion directory run build.ps1, then run the resulting Miso executable with --self-test from that directory. Check qa/result.txt. Use `node camp/updates/native/build.cjs pack-desktop "$STAGE" "$DEST" "$VERSION"` and run TestFeed.cs separately for windows and miso against their respective NativeUpdate.cs and executables. Publish with `python3 camp/updates/publish.py "$DEST" --desktop-native`. Both desktop channels advance in one feed commit and Android native stays unchanged. Starting with 3.7.29, either desktop app stages both installed channels under a per-user mutex. The other app checks for a new local manifest every three seconds and verifies the signature and executable hash. A failed fetch leaves a verified package ready and schedules a retry after the normal check interval. Each host controls its own idle restart. Run `test-pair.ps1` and `test-handoff.ps1` from the native directory to exercise both directions, an offline check, rejection of a package signed for the other channel and relaunch after the previous process exits. Include both tested executables in the Windows ZIP.

Starting with 3.7.30, test the Windows sign-in controls in the Miso self-test. It creates real Windows shortcuts inside a disposable test folder, checks stale paths, arguments, repeated setup, opt-out and name collisions, then removes the fixtures. The paired updater test also checks that startup targets pass channel and file verification. The desktop ZIP keeps both launchers together for first-time setup before any updates have downloaded. Preserve the existing Android APK when publishing desktop-only updates as Latest.

### Android only and public fallback

Android versions 3.7.12 through 3.7.18 use an hourly foreground interval. Android 3.7.29 retries a failed fetch after one minute. Checking manually bypasses the interval. A manual check can download an APK. Use **Install Android update** to apply a manually requested download. The idle installer handles automatic downloads. The App updates card is first on the Android Sync screen.

For an Android-only release, run the same prepare step, then build only the mobile project with the existing Boss Trail signing directory. Use these commands in the prepared destination with the same JDK and Windows SDK environment as the full release.

```powershell
$env:CAMP_SIGNING_DIR="$env:LOCALAPPDATA\MinehealthBossSigning"
if (!(Test-Path "$env:CAMP_SIGNING_DIR\Camp.p12")) {throw 'Missing Boss Trail certificate'}
Push-Location mobile/camp
try { & ./android/build.ps1 } finally { Pop-Location }
```

From the repo root run `node camp/updates/native/build.cjs pack-android "$STAGE" "$DEST" "$VERSION"`. Copy TestFeed.java to DEST. From DEST compile with `javac --release 8 -d . mobile/camp/android/NativeFeed.java TestFeed.java` and run `java -cp . org.minehealth.camp.TestFeed`. Verify that the APK certificate matches the prior release. After testing, publish with `python3 camp/updates/publish.py "$DEST" --android-native`. Run TestFeed again with `--live` to verify the served bytes.

For every Android release, attach the same signed APK to the latest GitHub Release as **Minehealth-Boss-Trail.apk**, targeting the staged source commit. Include its SHA-256 in the release notes. The in-app fallback and README rely on this stable filename. Verify the downloaded file from the latest release against the native feed hash before announcing it.

## Check linked device versions

In Windows Camp open **Sync & backup → Device updates → Check all devices**. The local row works without a room. For remote reports, link the other PC and your phone in Moonrise. From web build 31, linked devices reply automatically when a PC requests status. This applies to new and existing rooms. Turning off **Share this device’s update status** under **Sync & backup** stops replies on that device for the current room. An existing off setting stays off. Keep Camp open and connected during the check.

Reports show running native and web versions, the updater’s last known state, a pending build when present, and the time the reply arrived. Windows reads Miso’s running build from a session-local memory mapping. Closed or older Miso versions may have no report. This check does not request an install or start a download.

The existing encrypted room socket carries short-lived requests and replies. All members with the room key can decrypt them. A matching request ID and room side distinguish the other PC from the same-side phone. These are self-reported versions, not device attestations. The panel waits eight seconds, labels earlier results separately, and expires fresh status after one minute. A missing reply can indicate sharing is off, a disconnected app, an older build or a clock discrepancy. Reopening Camp clears the panel history. Leaving the room clears it immediately.

Run `python3 -B tests/device_updates.py` from Camp after a stock build to exercise the three-client flow with an isolated relay. Run the native handoff test to verify companion reporting.
