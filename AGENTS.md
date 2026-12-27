# Minehealth releases

For every app update, test the changes, review and commit the relevant source, tests and documentation on main, then push and verify the commit on GitHub main as part of the same task. Do this even for source-only updates. Keep unrelated edits, local tool settings, signing material, personal data and generated packages out of source commits. Never force-push.

For releases, commit before staging and follow camp/updates/README.md. The publisher pushes the staged source commit before updating camp-updates. If main has diverged, reconcile the changes and rebuild before publishing.
