# Plan

Status: accepted, M1 next · Owner: Olivier · Date: 2026-12-13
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
- [x] Owner answers the open questions
- [x] Push to `github.com/ogirard/lyra`
- [x] Caddy site `lyra.familiegirard.ch` on the Pi, with a placeholder page until the container exists (port 8090)
- [x] DNS record for `lyra.familiegirard.ch` (owner)

### M1 Core

- [x] Scaffold `Lyra.slnx`, projects, `Directory.Build.props`, `global.json`, CSharpier, `ci.yml`
- [x] Domain types and JSON storage with atomic write
- [x] Markup parser (version 2) with repair of bad input
- [x] Data folder, `dataVersion`, migration runner, backup ZIP
- [x] Legacy import of the three XML files, with a summary, as the command `Lyra.exe import-legacy <folder>`
- [x] Backup ZIP with a manifest, and restore
- [x] Search index and ranking
- [x] Sample songs (public domain) in German and English

Done when: the tests pass, and the import command converts the real data with zero lost songs, anchors and lists.

### M2 Design system and app shell

- [x] `design/tokens.json` and the token generator
- [x] Avalonia app with light, dark and auto mode
- [x] German and English strings, live language change
- [x] Fonts and icon
- [x] Main window with the three zones, empty states
- [x] Headless screenshot command

Done when: the owner approves the look from screenshots in both modes and both languages.

### M3 Library

- [x] Search field, result list, number + Enter
- [x] Song preview
- [x] Song editor with toolbar, anchors and live preview
- [x] New, duplicate, delete (with undo), number change
- [x] Lists: make, order, add, remove
- [x] Session history, save as list
- [x] Theme editor with light and dark colour sets
- [x] Settings page
- [x] Backup and restore in the UI (backup root folder, list of backups, restore with a safety backup first)
- [x] First-start flow (sample songs, hint to the import command)

Done when: a person can do all data tasks of the old app that section 10 of the legacy analysis lists.

### M4 Presentation

- [x] Projector window, screen selection, one-screen fallback
- [x] Renderer for the document tree with themes
- [x] Animated scroll, anchors, free space after the last line
- [x] Live zone: preview, anchor buttons, next and previous song, source list
- [x] Key map
- [x] Blank screen, presentation mode light or dark
- [x] Optional number splash
- [x] Layout in regions of a reference frame (title band, text area). The right column, the overlay and the full screen come with M8, see [layers.md](layers.md)

Done when: the owner runs a full mock service with the real data on two screens.

### M5 Reliability

- [x] Log files
- [x] Global crash handlers and run marker
- [x] Crash ZIP and the crash dialog with mail
- [x] Single-instance rule
- [x] Tests for migration failure and for a damaged data file

### M6 Distribution

- [x] `Lyra.Web`: `/api/info`, `/download`, `/install.ps1`, `/healthz`
- [x] Homepage in the app style, German and English, light and dark, with screenshots
- [x] Dockerfile and `docker-compose.yml`
- [x] `release.yml` and the release command in `Lyra.Tools`
- [x] Update check and update flow in the app
- [x] Runbooks: `docs/release.md`, `docs/server-setup.md`
- [x] Setup on the Pi: `~/lyra/docker-compose.yml` on port 8090, `lyra update`, nightly timer

Done when: an install from the homepage works on a clean PC, and version N updates itself to N + 1 with a data migration.

### M7 Pilot and 1.0

- [ ] Pilot in one service with the church, next to the old app
- [ ] Fix what the pilot finds
- [ ] Release 1.0.0

### M8 Layers (proposal first)

- [x] Spec and sketches for layers: [layers.md](layers.md)
- [ ] Owner decides the proposal [slides and panels](specs/slides-and-panels.md), which replaces layers
- [ ] Owner decision, then build

## Decisions of the owner (2026-12-13)

| # | Question | Decision |
|---|---|---|
| 1 | Repo name | New repo `github.com/ogirard/lyra`. The owner made it and pushed M0. |
| 2 | Direction of PageUp and PageDown | PageDown = next song (as presenter remotes send it). A setting gives the old direction. |
| 3 | Translations | No separate translation feature in the base presentation. The import appends the 3 legacy translations to the song as a block with an anchor. Later: a proposal for "layers" (see below). The presentation design must leave room for it. |
| 4 | Default data folder | `%LOCALAPPDATA%\Lyra\data`, with a setting for another folder. |
| 5 | Update of the Pi | Host command `lyra update` (pull and restart), plus an optional nightly timer. |
| 6 | Public address | `https://lyra.familiegirard.ch`, behind Caddy on the Pi (`rasparis`), like Blockwerk. |
| 7 | Crash mail | Open a mail with the ZIP attached, or show the ZIP to attach. No upload to the Pi. |
| 8 | Picture viewer, F3 to F8 files, cover window (F12) | Not in version 1. Add later if somebody needs them. |
| 9 | Operators and data | One notebook holds the data on its local disk. The users make backups by hand (OneDrive). Consequences: the legacy import is a command line (no UI needed), and the app gets a backup and restore function. |

## Idea for later: layers

Owner's idea (2026-12-13): the base presentation shows the song text. The operator can add more "layers" to it, for example a translation, a picture or a Bible verse.
Each layer has a clear place with a default: right column, overlay (for example a bottom band), or full screen (replaces the base presentation).
The operator selects a layer with one action in the live zone.

Plan: build the base presentation first (M4). Make the renderer a stack of regions from the start, so that a layer needs no rebuild.
After M4, write a proposal (spec and mockups) for layers. The owner decides then.

## Risks

| Risk | Answer |
|---|---|
| Song texts have copyright. | Real data never goes into the repo or the image. Samples are public domain only. |
| SmartScreen stops an unsigned EXE. | Install through PowerShell, as Blockwerk does. Note on the homepage. |
| A single-file Avalonia EXE is large (about 60 to 90 MB). | Accept it. Try trimming later, behind tests. |
| Font and DPI differences between notebook and projector. | The renderer scales from the height of the projector screen, not from points. Embedded fonts. |
| An update fails in the minutes before a service. | The banner offers, it never forces. The old EXE stays until the new one passes the hash check. |
