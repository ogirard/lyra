# Plan

Status: draft, waits for answers to the open questions · Owner: Olivier · Date: 2026-12-13
Related: [vision](vision.md), [architecture](architecture.md), [design](design.md), [legacy analysis](legacy-analysis.md)

## Way of working

- One milestone at a time. Each milestone ends with a state that runs and that the owner can try.
- Branch `feature/<area>-<name>` for each feature, merge to `main`.
- Tests first for `Lyra.Core`. Headless UI tests and screenshots for `Lyra.App`.
- Each architecture decision gets an ADR. Each work session gets an entry in `docs/log.md`.

## Milestones

### M0 Foundation (this commit)

- [x] Git repo, ignore rules, editor config, `VERSION`
- [x] `CLAUDE.md`
- [x] Legacy analysis, vision, architecture, design direction, plan
- [ ] Owner answers the open questions
- [ ] Push to `github.com/ogirard/lyra` (see open question 1)

### M1 Core

- [ ] Scaffold `Lyra.slnx`, projects, `Directory.Build.props`, `global.json`, CSharpier, `ci.yml`
- [ ] Domain types and JSON storage with atomic write
- [ ] Markup parser (version 2) with repair of bad input
- [ ] Data folder, `dataVersion`, migration runner, backup ZIP
- [ ] Legacy import of the three XML files, with a summary
- [ ] Search index and ranking
- [ ] Sample songs (public domain) in German and English

Done when: the tests pass, and a console command imports the real data with zero lost songs, anchors and lists.

### M2 Design system and app shell

- [ ] `design/tokens.json` and the token generator
- [ ] Avalonia app with light, dark and auto mode
- [ ] German and English strings, live language change
- [ ] Fonts and icon
- [ ] Main window with the three zones, empty states
- [ ] Headless screenshot command

Done when: the owner approves the look from screenshots in both modes and both languages.

### M3 Library

- [ ] Search field, result list, number + Enter
- [ ] Song preview
- [ ] Song editor with toolbar, anchors and live preview
- [ ] New, duplicate, delete (with undo), number change
- [ ] Lists: make, order, add, remove
- [ ] Session history, save as list
- [ ] Theme editor with light and dark colour sets
- [ ] Settings page
- [ ] Import from Lyra 2 in the UI, and the first-start flow

Done when: a person can do all data tasks of the old app that section 10 of the legacy analysis lists.

### M4 Presentation

- [ ] Projector window, screen selection, one-screen fallback
- [ ] Renderer for the document tree with themes
- [ ] Animated scroll, anchors, free space after the last line
- [ ] Live zone: preview, anchor buttons, next and previous song, source list
- [ ] Key map
- [ ] Blank screen, presentation mode light or dark
- [ ] Optional number splash

Done when: the owner runs a full mock service with the real data on two screens.

### M5 Reliability

- [ ] Log files
- [ ] Global crash handlers and run marker
- [ ] Crash ZIP and the crash dialog with mail
- [ ] Single-instance rule
- [ ] Tests for migration failure and for a damaged data file

### M6 Distribution

- [ ] `Lyra.Web`: `/api/info`, `/download`, `/install.ps1`, `/healthz`
- [ ] Homepage in the app style, German and English, light and dark, with screenshots
- [ ] Dockerfile and `docker-compose.yml`
- [ ] `release.yml` and the release command in `Lyra.Tools`
- [ ] Update check and update flow in the app
- [ ] Runbooks: `docs/release.md`, `docs/server-setup.md`
- [ ] Setup on the Pi with the owner

Done when: an install from the homepage works on a clean PC, and version N updates itself to N + 1 with a data migration.

### M7 Pilot and 1.0

- [ ] Pilot in one service with the church, next to the old app
- [ ] Fix what the pilot finds
- [ ] Release 1.0.0

## Open questions for the owner

| # | Question | Proposal |
|---|---|---|
| 1 | The legacy repo is `ogirard/lyra`. Which name gets the new repo? | Rename the old repo to `lyra-legacy`, make the new one `ogirard/lyra`, private. |
| 2 | In the old app PageUp loads the next song. Keep this direction? | PageDown = next (as presenter remotes send it), and a setting for the old direction. |
| 3 | Translations: only 3 exist. Drop the separate feature? | Yes. The import appends them to the song as a block with an anchor. |
| 4 | Where does the data folder live by default? | `%LOCALAPPDATA%\Lyra\data`, with a setting for another folder. |
| 5 | How does the Pi get a new web image without an admin page? | A host command `lyra update` (pull and restart), plus an optional nightly timer. |
| 6 | Which public address serves the homepage, and is TLS in front of it? | Needed for `install.ps1` and the update source. |
| 7 | Crash mail: is "open a mail with the ZIP attached, or show the ZIP to attach" enough? | Yes. No upload to the Pi, because there is no admin part to read it. |
| 8 | Do people use the picture viewer, the F3 to F8 files, or the cover window (F12)? | Out of scope for version 1 unless the answer is yes. |
| 9 | Does one PC hold the data, or do several operators have a copy each? | Decides if an export and import of the full data folder is part of version 1. |

## Risks

| Risk | Answer |
|---|---|
| Song texts have copyright. | Real data never goes into the repo or the image. Samples are public domain only. |
| SmartScreen stops an unsigned EXE. | Install through PowerShell, as Blockwerk does. Note on the homepage. |
| A single-file Avalonia EXE is large (about 60 to 90 MB). | Accept it. Try trimming later, behind tests. |
| Font and DPI differences between notebook and projector. | The renderer scales from the height of the projector screen, not from points. Embedded fonts. |
| An update fails in the minutes before a service. | The banner offers, it never forces. The old EXE stays until the new one passes the hash check. |
