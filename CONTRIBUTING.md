# Contributing to Minehealth

Camp lives under [camp](camp). The earlier dashboard and API live in the [original repository](https://github.com/Stormynubee/Minehealth). Keep changes scoped to the version you tested.

1. Create a branch from the latest main and start with [the build guide](docs/camp/BUILD.md).
2. Reproduce the issue with a fresh profile and an invented record. Add a regression test when practical.
3. Build the client and run `python check.py` from `camp`. For native changes also run the relevant host checks.
4. Review staged changes with `git diff --cached --stat` and `git diff --cached --check`. Keep credentials, personal study plans, signed builds and generated profiles outside the commit.
5. Describe the user-visible change, test coverage and anything still unverified. Include both phone and desktop screenshots for layout changes.

## What to preserve

- Local-only mode must work without an API or sign-in.
- Keep old backups readable. Exercise two offline edits, a reconnect and a failed transfer if you change the record format.
- Keep deadlines and alarm times in India Standard Time. A personal timer must leave the chart intact.
- Preserve explicit opt-in for remote services. New storage keys should declare whether they sync.

For private reports, see [SECURITY.md](SECURITY.md).
