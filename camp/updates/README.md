# Boss Trail app updates

The personal Windows and Android shells include a pinned verifier and an offline copy of Camp. Public Community builds remain unconfigured. The update feed is independent of pairing and sync. Checks contact raw.githubusercontent.com on startup, when connectivity returns and every 15 minutes while visible. A foreground event also checks if due. Each device downloads only its own channel.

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

Starting with native version 30710, Camp for Windows and Miso each check their own channel on launch and hourly. The original executables remain launchers for verified copies under %LOCALAPPDATA%\MinehealthCamp\native. Exit the app fully, including the tray, to switch builds. If a signed native build itself fails to start, close the app and move the affected channel folder aside to run the bundled copy. Preserve the rest of MinehealthCamp.

The Android app checks on gaining focus, at most hourly within a process. Downloads are cached for installation at the next cold launch. Android controls permission and installation confirmation. The updater accepts only a higher version of the same package signed by the installed certificate. The Android package signing key and the feed signing key must both be retained.

Use a fresh prepared web stage with the current web revision embedded. From the repository root in WSL set STAGE to that directory, DEST to a fresh Windows-accessible build directory, VERSION to the next Android version code and SDK and LOADER to absolute Windows paths for the WebView2 net462 directory and x64 loader. Use the same native revision for all three channels.

```sh
node camp/updates/native/build.cjs prepare "$STAGE" "$DEST" "$VERSION"
cp camp/updates/native/{build.ps1,test.ps1,TestFeed.cs,TestFeed.java} "$DEST"
(cd "$DEST" && powershell.exe -NoProfile -File build.ps1 -Sdk "$SDK" -Loader "$LOADER")
node camp/updates/native/build.cjs pack "$STAGE" "$DEST" "$VERSION"
(cd "$DEST" && powershell.exe -NoProfile -File test.ps1)
# After tests and release review
python3 camp/updates/publish.py "$DEST" --native
```

The signed metadata binds platform, version and both encrypted and decrypted SHA-256 hashes. The native client verifies the signature and ciphertext before decryption. Native and web releases share one branch and preserve each other's files. Each native publication replaces all three native channels. A native release includes the current web updater, so keep its embedded web version consistent with the corresponding published web build.
