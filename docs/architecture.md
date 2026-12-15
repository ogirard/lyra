# Architecture

Status: proposal · Owner: Olivier · Date: 2026-12-13
Related: [vision](vision.md), [legacy analysis](legacy-analysis.md), [design](design.md), [plan](plan.md)

Each decision in this document is a proposal until an ADR in `docs/adr/` records it.

## 1. Stack

| Area | Choice | Reason |
|---|---|---|
| Runtime | .NET 11, C# | The owner knows it best. SDK 11.0.101 is on the dev machine. |
| Desktop UI | Avalonia (latest stable, verify at scaffold time), MVVM with CommunityToolkit.Mvvm | Publishes as one self-contained EXE. Own renderer, so the app looks the same on each PC. Light and dark variants are built in. Runs on macOS and Linux for free. |
| Data | JSON files in one folder, System.Text.Json with source generation | About 1100 songs and 1.2 MB. A person can read, copy and repair the files. No database engine in the EXE. |
| Search | Own in-memory index in `Lyra.Core` | The data is small. Lucene is not necessary. |
| Web | ASP.NET Core minimal API that serves one static page | Same pattern as Blockwerk, without the admin part. |
| Tests | xUnit, Avalonia.Headless for UI and screenshot tests | Same pattern as Blockwerk. |
| Format | CSharpier, `.editorconfig`, warnings as errors | Same pattern as Blockwerk. |

Options that lost:

- **WPF**: mature and Windows-only. Single-file publish works, but the look depends more on own templates, and there is no path to other platforms.
- **WinUI 3**: single-file publish is hard, and the tooling is less stable.
- **Blazor Hybrid / WebView2**: needs the WebView2 runtime and makes exact control of two windows on two screens harder.
- **SQLite**: good, but it adds a native library and hides the data from the users. The data volume does not need it.

## 2. Solution layout

```
Lyra.slnx
VERSION                     one source for the version
design/tokens.json          one source for colours, type and spacing
samples/                    sample songs (public domain only)
src/
  Lyra.Core/                domain, markup, storage, migration, legacy import, search, update check
  Lyra.App/                 Avalonia app: shell, library, editor, themes, presentation, crash dialog
  Lyra.Web/                 ASP.NET host: homepage, /api/info, /download, /install.ps1
  Lyra.Tools/               dev CLI: tokens, screenshots, release
tests/
  Lyra.Core.Tests/
  Lyra.App.Tests/           headless UI tests
  Lyra.Web.Tests/
docs/
```

`Lyra.Core` has no UI dependency. All rules that a test can check live there.

## 3. Domain model

| Type | Fields |
|---|---|
| `Song` | `id` (GUID), `number` (unique integer), `title`, `text` (Lyra markup), `remark`, `themeId` (optional), `tags` (song tags: lower case, without "#"), `created`, `modified` |
| `Theme` | `id`, `name`, text font and size, title mode, title font and size, a `light` and a `dark` colour set (text, background, optional `backgroundEnd` for a vertical gradient, title text, title background, accent), optional background image (stored in the data folder) |
| `SongList` | `id`, `name`, `created`, ordered `songIds`. A search list has `query` and `titleOnly` instead, and Lyra runs the search each time it shows the list |
| `Settings` | UI language, app theme mode (light, dark, auto), presentation mode (light, dark), default theme, presentation screen, key map, update source, mail address for crash reports |

A song id is a GUID, so a number change does not break a list.

### 3.1 Song text markup (version 2)

The text stays one continuous string with a small tag set. The import maps the old tags one to one.

| Old tag | New tag | Meaning |
|---|---|---|
| `<jumpmark name="X" />` | `<anchor name="X" />` | Named jump target |
| `<refrain>` | `<refrain>` | Refrain block |
| `<special>` | `<aside>` | Text that people do not sing |
| `<b>`, `<i>` | `<b>`, `<i>` | Bold, italic |
| `<pN>` | `<indent n="N">` | Block indent |
| `<pagebreak />` | removed | Not in use |
| – | `<slide name="X" />` | Starts a new slide, ADR 0010 |
| – | `<image key="K" align="center" width="60%" />` | A picture on a line of its own, ADR 0010 |
| – | `<note>`, `<quote>` | Panels: a note box and a quote box, ADR 0012 |
| – | `<background key="K" dim="60" />` | A picture behind the full slide, ADR 0012 |

A parser in `Lyra.Core` turns the text into a document tree: slides, lines, runs, anchors and pictures. See [slides and pictures](specs/slides-and-pictures.md). The renderer and the search both use this tree.
The parser repairs unbalanced tags and never fails on bad input.
The editor shows the plain markup with syntax colours, a toolbar and a live preview at the side. The editor control is AvaloniaEdit. `MarkupHighlighter` in `Lyra.Core` finds the tags and the styled parts. ADR 0008.

### 3.2 Translations

The real data has 3 translations. People use anchors ("Englisch", "Deutsch") and unsung text for this job.
Decision: no separate translation feature in the base presentation. The import appends each legacy translation to its song as a block with an anchor ("Übersetzung (en)").
A translation can also go on a slide of its own.

## 4. Data folder

Default: `%LOCALAPPDATA%\Lyra\data`. The settings can point to another folder (for example a synchronised folder).

```
%LOCALAPPDATA%\Lyra\         the app home (LYRA_HOME overrides it for tests and screenshots)
  settings.json        the settings, also the path of the data folder
  source.txt           the update address, written by install.ps1
  logs/                lyra-2026-12-13.log, newest 14 kept
  crash/               crash reports (ZIP)
  running/             run markers
  update/              the downloaded new EXE and the helper script
  data/                the data folder (default)
    lyra.json          { "dataVersion": 1, "createdWith": "0.1.0", "lastWrittenWith": "0.1.0" }
    songs.json
    themes.json        { "defaultThemeId": "…", "themes": [ … ] }
    lists.json
    images/            pictures of songs and theme backgrounds, named by a hash of the content
    backups/           automatic daily backups before the first change of a day, newest 30 kept
```

Rules:

0. The settings can move the data folder. Settings, logs and crash reports stay in the app home, so that they never go into a synchronised folder.
1. Each change saves at once. There is no "apply" step. The write is atomic (write a temp file, then replace).
2. A second instance of the app does not start. It brings the first one to the front.
3. The app refuses a folder with a higher `dataVersion` and tells the user to update.

### 4.1 Migration

- `dataVersion` in `lyra.json` is an integer.
- `DataMigrations` holds an ordered list of steps. Step N goes from N to N + 1. New steps go at the end.
- At start, before the UI opens: if the folder is older, the app makes a backup ZIP, runs the steps on a copy, then replaces the files.
- A failed step leaves the folder unchanged and shows the crash dialog.
- A patch release never changes the data format.

### 4.2 Backup and restore

One notebook holds the data. The users keep copies in OneDrive or a similar folder. The app supports this with one backup format.

- **Backup**: the app writes a snapshot of the data folder as one ZIP into the backup root folder (a setting, for example a OneDrive folder).
  Name: `lyra-backup-2026-12-13-093012.zip`. The automatic daily backups in `data/backups/` use the same format.
- **Restore**: the user selects a ZIP from the list of the backup root folder, or any ZIP file. The app shows the manifest, makes a safety backup of the current data, then replaces the data folder.
- Each ZIP has `manifest.json` at its root:

```json
{
  "format": "lyra-backup",
  "formatVersion": 1,
  "createdUtc": "2026-12-13T09:30:12.345Z",
  "appVersion": "1.2.0",
  "dataVersion": 3,
  "counts": { "songs": 1093, "themes": 7, "lists": 6 },
  "files": [ { "path": "songs.json", "bytes": 1234567, "sha256": "…" } ]
}
```

Rules for compatibility:

1. `formatVersion` describes the ZIP layout and the manifest. `dataVersion` describes the data files in it. The two change apart.
2. Restore accepts each `formatVersion` that it knows. Version 1 is the only one now. A reader for an old `formatVersion` stays in the code when a new one comes.
3. Restore of an older `dataVersion` puts the files in place, then runs the normal migration (section 4.1).
4. Restore of a newer `formatVersion` or `dataVersion` stops with a clear message: update Lyra first.
5. Restore checks the SHA-256 value of each file before it changes anything.
6. Unknown fields in the manifest are ignored, so that a newer app can add fields.

### 4.3 Legacy import

- A command of the app EXE: `Lyra.exe import-legacy <folder> [--replace | --merge] [--dry-run]`. The folder holds `lyrasongs.xml`, `lyrastyles.xml` and `lists.xml`.
  The operator at the church can run it. No UI is necessary. A UI entry can come later.
- The import makes a backup of the current data first.
- The import reads all three files, converts the markup, repairs defects, and prints a summary (counts, repairs, warnings). `--dry-run` prints the summary and writes nothing.
- A legacy style becomes a theme. Its colours fill the matching variant (dark for light text on a dark background). The app derives the other variant.
- The import removes the trailing blank lines of a song. The renderer adds free space after the last line itself.
- `--replace` replaces the sample data. `--merge` adds songs whose number is free and reports the others.
- The legacy files use Windows-1252 text in places, an inline DTD, and escaped tags. The reader accepts all of this and never loads external entities.
- A test with the real files runs on the dev machine only. The real data never goes into the repo.

## 5. Presentation

- A second top-level window, no border, full bounds of the selected screen. The settings remember the screen by its device name, with a fallback to "not the primary screen".
- With one screen only, the presentation opens as a normal window (for tests and for practice).
- "Full screen here" (F5 or the button in the live zone) shows the presentation full screen on the screen of the main window. A mouse move shows a control bar and the button "Leave full screen". The bar hides after 2.5 seconds. The song number shows quietly at the top left and hides with "blank". This window has the focus and uses the same live keys. Esc or F5 ends the mode. ADR 0007.
- The mouse wheel over the preview scrolls the presentation by two steps for each notch.
- The renderer is one custom control. It draws the document tree with the theme, in the light or the dark colour set.
- The text is continuous. Scroll moves are animated (about 250 ms) so that the congregation can follow.
- The control panel in the main window shows a live preview of the projector picture, the slides and anchors as buttons, and the source list.
- The live zone and the full screen bar use one order: the previous song at the left, a group for the song on show (slides, scroll, anchors), the next song at the right. The buttons of slides and anchors stay in place while they show, so a click always reaches them. In the full screen bar a button acts on the press.
- Presentation mode (light or dark) is a setting of its own. One click in the control panel changes it during a service.

Keys work in the main window while a song is on show. The focus never needs to go to the projector window.

| Key (default) | Action |
|---|---|
| Up, Down | Scroll by one step |
| Space, Shift+Space | Scroll by most of one screen |
| Home, End | Top, end |
| 1 to 9 | Jump to anchor 1 to 9 |
| Tab, Shift+Tab | Next, previous anchor |
| Right, Left | Next, previous slide |
| PageDown, PageUp | Next, previous song in the source list (a setting reverses this, as in the old app) |
| B | Blank screen on/off |
| Esc | Close the presentation (in "full screen here": leave full screen) |
| F5 | Full screen on the screen of the main window, on/off |
| Alt (hold 0.8 s) | Show the key caps on the visible buttons |
| F1 | Open the help (the topic "keys" lists the keyboard shortcuts) |
| Ctrl+F or `/` | Focus the search field |
| digits + Enter in the search field | Show the song with that number |

### 5.1 Phone remote

A phone in the same network controls the live zone through a web page. `RemoteServer` (Kestrel, in the app) gives the page and one WebSocket for each phone. `RemoteService` starts the server by the settings (`RemoteOn`, `RemotePort`, `RemoteKey`), sends the state as JSON and a PNG preview, and does the commands of the phone on the UI thread. A phone must send the secret key from the QR code first. `RemoteKey` and `RemoteCommand` in `Lyra.Core` hold the rules that a test checks. ADR 0011.

### 5.2 Layout

The layout engine (`SongLayoutEngine`) places one slide of a song in the regions of a 1080 pixel reference frame: the title band and the text area.
The canvas scales the frame to the screen. `Pictures` loads the pictures of the data folder once and keeps them in a cache.

## 6. Search

- One field. The search runs on each key press with a short delay.
- An integer finds the exact number first, then numbers that start with it.
- Other words: prefix match on normalised words (lower case, no diacritics, ä = ae also matches). All words must match (AND). Quotes make a phrase.
- A word with "#" is a song tag: the song must have a song tag that starts with it (`#adv` finds `#advent`). It works together with the other words.
- Rank: number, then title, then first line, then other text.
- The result list shows the line that matched.

## 7. Distribution and update

Same pattern as Blockwerk (ADR 0025 and 0061 there), reduced to what Lyra needs.

### 7.1 Build

- `VERSION` is the one source. `Directory.Build.props` reads it.
- `ci.yml`: on push to `main` and on each pull request. Format check, build, test.
- `release.yml`: on a published GitHub release. It checks that the tag is `v$(cat VERSION)` on `main`.
- A Windows runner tests and publishes `Lyra.exe` (`dotnet publish -r win-x64`, self-contained, single file, about 65 MB with the web server of the phone remote). The Windows SDK embeds the icon, which a Linux build cannot do.
- A Linux runner puts `Lyra.exe` into `dist/` and builds the image `ghcr.io/ogirard/lyra-web` for `linux/arm64` and `linux/amd64`. No stage needs emulation.
- The workflow also attaches `Lyra.exe` to the GitHub release.
- The runbook is [release.md](release.md).

### 7.2 Web container on the Pi

| Route | Content |
|---|---|
| `GET /` | The homepage (one page, German and English, light and dark) |
| `GET /api/info` | `{ "name": "Lyra", "version": "1.2.0", "file": "Lyra.exe", "bytes": 61234567, "sha256": "…", "notes": { "de": "…", "en": "…" } }` |
| `GET /download/Lyra.exe` | The EXE, with range requests |
| `GET /install.ps1` | The install script |
| `GET /healthz` | Health check |

There is no admin part, no login and no database. The container has no volume.

Setup on the Pi (`rasparis`, arm64):

- Public address `https://lyra.familiegirard.ch`. DNS: CNAME to `fam-girard-fuchur.asuscomm.com`, like Blockwerk.
- Caddy (`/etc/caddy/Caddyfile`) terminates TLS and sends the site to `localhost:8090`. Until the container runs, Caddy shows a placeholder page.
- `~/lyra/docker-compose.yml` runs `ghcr.io/ogirard/lyra-web` on `127.0.0.1:8090`. `LYRA_PUBLIC_URL` gives the address for the install script.
- Host command `lyra update` (`deploy/lyra`): pull the image, restart when it changed. The timer `lyra-update.timer` runs it each night at 03:30.
- The runbook is [server-setup.md](server-setup.md).

### 7.3 First install

The homepage shows one line as the recommended way:

```powershell
irm https://lyra.familiegirard.ch/install.ps1 | iex
```

The script downloads `Lyra.exe` to `%LOCALAPPDATA%\Programs\Lyra`, writes the source address to `%LOCALAPPDATA%\Lyra\source.txt`, and makes a shortcut on the desktop and in the start menu.
A download with PowerShell has no web mark, so SmartScreen does not stop the EXE.
The second way is a direct download of the EXE, with a note about SmartScreen.

### 7.4 Update in the app

1. At each start, on a background task: `GET <source>/api/info` with a time limit of 4 seconds. An error shows nothing.
2. If the version is higher, a quiet banner shows "Version X is ready" with **Update now** and **Later**. It never opens during a presentation.
3. **Update now** downloads the EXE to a temp file and checks the size and the SHA-256 value.
4. The app writes a small helper script, starts it hidden, and quits.
5. The script waits for the process to end, replaces the EXE, and starts the new one. After a failure it starts the old one and writes `update-error.txt`.
6. The new version runs the data migration (section 4.1).

The SHA-256 check is an addition to the Blockwerk pattern. Code signing is out of scope.

## 8. Crash handling

- Global handlers for the UI thread, tasks and the app domain write a crash report to `%LOCALAPPDATA%\Lyra\crash\`.
- An error on the UI thread does not stop the app, so that a running presentation stays on the projector. The dialog opens next to it.
- A fatal error writes the report and a note. The next start shows the dialog for it. A run marker file shows that the last run did not end normally, and the log records it.
- The report is one ZIP: exception with stack trace, app version, Windows version, screen setup, settings, the last log files, and what the user did last (screen and action names only).
- Song data is not in the ZIP by default. A check box adds the data files.
- The dialog shows what the ZIP holds, and offers **Send by mail**, **Show file** and **Close**.
- **Send by mail** opens a new mail in the default mail program with the address, subject and text. It attaches the ZIP through Simple MAPI where the mail program supports it. If not, it opens the folder with the ZIP selected and asks the user to attach it.
- The address field is free text. The app remembers the last value.

## 9. Localization and themes

- UI strings: `src/Lyra.App/Lang/de.json` and `en.json` as embedded resources, flat keys with dots (`search.placeholder`). Code uses keys only. Tests fail when a key is missing in one language, when the code uses an unknown key, or when the placeholders differ.
- German uses Swiss spelling (no ß) and the Du-form. The language changes without a restart.
- App theme: light, dark, auto (follows Windows, changes live).
- `design/tokens.json` is the one source for colours, type and spacing. `Lyra.Tools tokens` writes the Avalonia resources and the CSS variables for the homepage. A test fails when a generated file is old.

## 10. Out of scope for version 1

Picture viewer, F-key file launcher, HTML export, LTX import, print, write protection with password, the cover window for the primary screen, song statistics, code signing, an installer package, a legacy import in the UI. Panels next to the song (a right column, a band): the slides of M8 replace them.
