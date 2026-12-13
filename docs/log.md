# Log

Newest entry first.

## 2026-12-13 – Build the app, the web site and the release flow (M1 to M6)

- Core: model, markup version 2, JSON storage, migration, backup ZIP with manifest, legacy import, search, update client, diagnostics. A test imports all 1093 real songs when the data is on the machine.
- App: library with search, song view, editor with toolbar and preview, lists with history, theme editor, settings with backup and restore, live zone with preview and anchors, projector window, key map, number splash, update banner.
- Reliability: logs, crash report ZIP with a dialog and mail (Simple MAPI, else mailto and Explorer), run marker, single instance, clear error for a damaged data file.
- CLI: `Lyra.exe import-legacy <folder> [--replace|--merge] [--dry-run] [--data <folder>]`, `Lyra.exe --version`.
- Web: `Lyra.Web` with homepage (German and English, light and dark), `/api/info`, `/download/Lyra.exe`, `/install.ps1`, `/healthz`. Dockerfile, compose file, host command `lyra`, nightly timer.
- Release: `release.yml` builds `Lyra.exe` on Windows, then the image for arm64 and amd64. `Lyra.Tools release` makes the GitHub release.
- Tools: `icon` draws the lyre mark and the icons, `screenshot` renders 26 screenshots headless.
- Docs: ADR 0001 to 0005, `release.md`, `server-setup.md`, `layers.md` (M8 proposal), architecture updated.
- Tests: 83 (core 70, app 8, web 5). Format check and build without warnings.
- Not done: the first release and the setup on the Pi. They wait for the owner.

## 2026-12-13 – Record the owner decisions and prepare the Pi

- Recorded the answers to the 9 open questions in `docs/plan.md`.
- Added backup and restore with a versioned manifest, and the legacy import as the command `Lyra.exe import-legacy`.
- Added the idea of layers (M8) and regions in the renderer.
- Pi `rasparis`: added the Caddy site `lyra.familiegirard.ch` (to `localhost:8090`, placeholder page until the container runs). Backup of the old Caddyfile in `/etc/caddy/Caddyfile.bak-*`. Made the folder `~/lyra`.
- The owner added the DNS record (CNAME to `fam-girard-fuchur.asuscomm.com`). HTTPS works.

## 2026-12-13 – Start the rebuild

- Analyzed the old app and the real data. Result: `docs/legacy-analysis.md`.
- Studied the release and update pattern of Blockwerk.
- Looked at the church site for the design direction.
- Made the repo with `CLAUDE.md`, vision, architecture proposal, design direction and plan.
- No code yet. The plan waits for the owner's answers to the open questions.
