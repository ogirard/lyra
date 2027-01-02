# Log

Newest entry first.

## 2027-01-02 – Mark the deploy hook as replaced

- Pi `rasparis`: the agent of the App Platform took over the deploy hook. Addresses, port and tokens are the same.
- Added a note to `docs/server-setup.md`. The old service is off.

## 2026-12-17 – Release 1.3.1

- VERSION 1.3.1 and the release notes.

## 2026-12-17 – Two sections in the live zone

- The live zone has the sections "Style" (theme, light or dark) and "Presentation" (text, controls, stop). Each control is 36 px high, with more space between the sections. The phone remote has the same sections.
- Light or dark is a switch with a sun and a moon. The chosen mode is filled. Before, the button showed the other mode.
- "Leer" is now "Text aus" and changes to "Text ein" ("Hide text", "Show text"). Its icon is an empty projection screen or a screen with text.
- The icon of "Steuerung" is a screen with a bar at the bottom, not the sliders. The button in the control bar and the button "Steuerung zeigen" add an arrow down or up.
- The box of slides and anchors has room for three anchors, also when a song or a slide has fewer or none. The buttons below keep their place. A test covers this.
- In a low window, the preview gets smaller, so that the buttons of the live zone stay in view. A test in `MainWindowTests` covers this.

## 2026-12-17 – Song title in the control bar only

- Full screen no longer shows the number and the title at the top left. The box covered the first line of the song.
- The control bar shows the mark of the song (the note and the number in the warm colour, as in the song view) and a larger title. The dot between the number and the title is gone.
- A test in `MainWindowTests` covers this. All screenshots with the live zone or the control bar are new.

## 2026-12-15 – Release 1.3.0

- VERSION 1.3.0 and the release notes.

## 2026-12-15 – UI polish, panels, slide backgrounds

- New markup: `<note>`, `<quote>` and `<background key="K" dim="60" />`. The old tags and the legacy import do not change. The data version stays 1. ADR 0012.
- The editor toolbar has three labelled groups: Format, Navigation, Insert. New buttons "Hintergrund", "Notiz", "Zitat". Completion proposes the new tags and the `dim` values.
- The built-in themes have a new look: a soft vertical gradient (new optional colour `backgroundEnd`), new sizes and colours, and the serif font Source Serif 4 for "Papier". An existing data folder keeps its stored themes. The new button "Zurücksetzen" in the theme editor restores the shipped state, with undo.
- The projector fades the text softly at the top and the bottom edge. A title band has an accent line. A refrain bar runs over the full block.
- Fonts: Source Serif 4 is in the EXE. The homepage and the phone remote load Inter from their own server. Before, a device without Inter showed another font. Text has grey edges. ADR 0013.
- Icons: one set (Fluent System Icons) for the app, the phone remote and the homepage, from `design/icons/icons.json`. The app holds the icon font, so Windows 10 shows the same icons. New icons for refrain, aside, indent, anchor, background, note, quote, more and reset.
- App polish: softer pane shadows, a deeper shadow for the control bar, equal gaps in the live zone, readable disabled fields, and an icon button for "save search as list" (the result count had no room).
- The phone remote and the homepage have a new look with the same tokens: cards, soft shadows, line icons, larger touch targets. The homepage names the new features.
- Fix: a bad `dim` value gives the default 60.
- Tests: note, quote and background in `MarkupTests`, `MarkupCompletionTests`, `MarkupHighlighterTests`, `StoreTests`, `SlideTests`. New `FontTests` (the serif font and the icon font are in the app). `RemoteServerTests` checks the font route.
- All screenshots are new.

## 2026-12-14 – Release 1.2.0

- VERSION 1.2.0 and the release notes.

## 2026-12-14 – Phone remote

- A phone in the same network controls the presentation. The phone page shows the same controls as the live zone: preview, slides, anchors, scroll, previous and next song, theme, controls, blank, mode, stop, and where the song shows. ADR 0011.
- Lyra holds a small web server (Kestrel). A setting switches it on (off by default). The live zone has a phone button with a flyout: the QR code, the address and the number of phones. The settings have the switch, the port and "New key".
- The QR code holds the address and a secret key (128 bits) in the fragment. A wrong key closes the connection.
- New colour tokens `qr-ink` and `qr-paper`. New help topic "remote". New screenshots `remote-*`.
- Tests: `RemoteTests` (key, command), `RemoteServerTests` (key check, messages, page), and a main window test for the commands.

## 2026-12-14 – Release 1.1.0

- VERSION 1.1.0 and the release notes.

## 2026-12-14 – Controls switch, anchors follow

- A new switch turns the controls of "full screen here" on or off: "Steuerung" in the live zone, a small button right of "Leer" in the control bar, and the key C. It is part of the presentation state (`ControlsOn`) and holds for the session. When the controls are off, a mouse move shows only a small flat button "Steuerung zeigen" at the bottom centre. The song title at the top left goes with the controls.
- The anchor row of the control bar and the list of the live zone scroll to the current anchor (`FollowCurrent`).
- The inner area of the control bar has a minimum width of 660 px, so the bar keeps its width for most songs. Many slides or anchors make it wider.
- The anchor row of the control bar is as high as a button, so the bar keeps its height with anchors. The scroll bar runs below the chips.
- The controls switch has its own icon (sliders, `Icon.Controls`) in the bar, the live zone and the small button. The eye stays with "blank".
- New screenshots `here-off-*`.

## 2026-12-14 – Live theme, anchor box, editor layout

- The live zone has a theme choice below the title. It holds for the song on show and for this session only (`PresentationState.OverrideTheme`). Lyra does not save it. "Reset" loads the saved theme. A test covers this (`ThemeOverrideTests`).
- The slides and anchors of the live zone stand in a light box (`Border.jumpBox`). The box is as high as its content, up to the free height of the pane, then it scrolls.
- In full screen, the row of anchors scrolls sideways when it is wider than 440 px.
- The control bar of full screen is more transparent: the new token `surface-acrylic` (55 %). The inner box is `surface-veil`.
- The editor: the tag field looks like a text box. The tags are below the song text, above the remark. The theme choice is above the preview.

## 2026-12-14 – Glass, song title in full screen, default slide names

- The glass behind the controls of "full screen here" follows the song: after each draw of the song, `BackdropBlur` draws a copy of the same presentation state at a tenth of the size and shows it scaled up. It follows a scroll, a new slide and the presentation mode.
- The buttons in the control bar are a veil (`surface-veil`), so the song shows through them too.
- In full screen, the number and the title of the song stand at the top left on the same glass. They show and hide with the controls.
- The live zone: the theme choice is now above the three buttons. The title and the anchors come first.
- The editor gives a new slide a default name ("Seite 2"), like an anchor ("Strophe 3"). This also applies to a slide or an anchor from the completion. The name is selected, so typing replaces it.

## 2026-12-14 – Release 1.0.0

- `VERSION` is 1.0.0, on the request of the owner. The release notes name song tags, search lists, the list filter and the full screen overlay.
- The data format stays at version 1. The new fields are optional.

## 2026-12-14 – Filter for the lists

- A field above the lists filters them by name. "Shown today" always stays. The column shows about seven lists, then a scroll bar. A list that the filter hides stays open below.

## 2026-12-14 – Homepage as feature highlights

- The hero text names the problem and how Lyra solves it, without keys or other details of use.
- "Was Lyra kann" has six short highlights. The gallery title is "Drei schöne Standard-Themes für den Beamer" and says that you can add your own themes. The gallery shows two more screenshots: lists with saved searches, and slides with pictures.

## 2026-12-14 – Full screen overlay

- In "full screen here" and in the window, the song number at the top left shows and hides with the controls. A permanent number or title is a setting of the theme.
- The control bar is glass (`surface-glass`) over a blurred copy of the song. `BackdropBlur` draws the part of the `SongCanvas` behind the bar with a blur, and draws again after each draw of the canvas.

## 2026-12-14 – Song tags, search lists and a new lists pane

- A song has song tags (`tags`, lower case, without "#"). The detail view shows them as badges. A click on a badge searches the tag. The editor has a tag field: "#tag" and Enter adds a tag, the field proposes the known tags, and "x" or Backspace removes a tag.
- The search takes "#tag" words: the song must have a song tag that starts with the word. `SongTags` in `Lyra.Core` holds the rules. New tests in `TagTests`.
- A list is a song list or a search list. A search list keeps `query` and `titleOnly` and runs the search each time. "Save as list" above the library results makes one. "Copy as song list" turns the current results into a song list. A search list takes no song from "Add to list".
- The lists pane shows all lists at the top, each with an icon for its kind (history, song list, saved search) and its count. Below: the kind, the name, then the number field (song list) or the search field (search list), and the songs. Alt+↑, Alt+↓ and Del move and remove a song in a song list.
- The sample data has song tags and the search list "Englische Lieder". New screenshots: `lists-*` and `lists-search-*`.
- The data format stays at version 1. The new fields are optional, so old files load without a change.

## 2026-12-14 – Release 0.6.0

- `VERSION` is 0.6.0. The release notes name slides and pictures, tag proposals, the live switch, movable columns, the theme editor and the update check.
- The data format stays at version 1. The theme background moved into each mode without a migration, because there are no users yet (decision of the owner).

## 2026-12-13 – Theme edit mode, colour picker, picture per mode, window controls

- The colour circles show their colour also in the view mode, at full strength and without a click. The colour is the content of the swatch button, so the disabled style does not hide it. The screenshots include `themes-view-*`.

- The theme editor opens in a view mode. "Bearbeiten" opens the fields, "Speichern" writes the theme, "Abbrechen" drops the changes. The theme list waits during the edit. The auto-save is gone.
- A click on a colour circle opens the Avalonia colour picker (package `Avalonia.Controls.ColorPicker`). "Übernehmen" sets the hex value. The hex box stays.
- Each mode has its own background picture and opacity. They moved from `Theme` into `ThemeColors` (`light.backgroundImage`, `dark.backgroundImage`). The format stays at version 1, because there are no users yet.
- The theme preview uses a built-in sample song with a verse, a refrain and an aside, in the language of the app.
- On a PC with one screen, the projector window shows the controls of "full screen here" on a mouse move. "Vollbild öffnen" (F5) changes to the full screen. A projector screen still shows no controls.
- The normal projector window starts at 1280 × 720 and keeps its last position and size (`projectorWindowPlacement`).

## 2026-12-13 – Live switch, live dot, movable columns

- The live header has the switch "Vollbild | Beamer | Aus" while a song is live. Without a second screen the middle choice is "Fenster". It replaces the buttons "Vollbild" and "Beamer aus".
- The live dot is an empty ring without a song ("Wähle ein Lied zum Zeigen"), red while a song is live, and glows with a red "Live" while a window shows the song. The empty preview says "Keine Präsentation".
- The user drags the gaps between the columns. The settings keep the widths (`leftColumnWidth`, `liveColumnWidth`).
- Song numbers with four digits no longer cover the title in the song list and in the lists.
- Alt shows no key caps on hidden or disabled buttons. An adorner drew them also when a parent was hidden.

## 2026-12-13 – About, shortcuts, built-in themes

- The help topic "keys" is now "Tastenkürzel" / "Keyboard shortcuts". The live zone shows no Alt hint and no "All keys" button. F1 opens the help.
- The live zone shows only the names of the previous and the next song, without "Vorheriges" and "Nächstes".
- The help topic "about" shows the version large and a button "Nach Updates suchen". A manual check ignores the setting "check at start". The topic names the authors, as the site does.
- The three built-in themes "Nacht", "Papier" and "See" are always there: at the start, after a legacy import and after a restore. The operator cannot delete them.
- Site: the direct download of Lyra.exe has its own box "Ohne PowerShell".

## 2026-12-13 – Live controls, title bar clicks, tag proposals

- The search and the navigation in the title bar take clicks and show hover again. They have the window role "User" (ADR 0009).
- Live zone and full screen bar: the previous and the next song stand at both sides. The group in the middle moves in the song on show: slides, scroll, anchors. The songs use skip icons, the slides arrows and a page icon.
- A click on an anchor or a slide acted only at the second try during a scroll. The app replaced the buttons to mark the current anchor. It now changes the mark in place. In the full screen bar a button acts on the press.
- The editor proposes the marks after "<", with a short explanation, and the values after align=" and width=" in a picture line. Ctrl+Space opens the proposals at any place. The rules are in `MarkupCompletion` in `Lyra.Core`.
- The README shows current screenshots and no link to the site.

## 2026-12-13 – Slides and pictures

- A song can have more slides: `<slide name="…" />` starts a new slide, which covers the slide before it. → and ← change the slide. The live zone shows a slide row above the anchors, and the full screen bar has arrow buttons. The next song starts on slide 1. ADR 0010, [spec](specs/slides-and-pictures.md).
- A song can show pictures: `<image key="…" align="center" width="60%" />`. The editor button "Image" copies the picture into `images/` and inserts the tag. A double click on the tag shows the picture. The key is a hash of the content.
- Lyra deletes the pictures that no song and no theme uses, at start and after each change. The backup holds all pictures.
- The editor preview shows the slide of the caret. The song view shows the slide names and a label for each picture.
- The screenshot tool runs the dispatcher loop while it waits. Before, the live screenshots showed the text at half opacity.
- Clean-up: the old drafts `layers.md` and `slides-and-panels.md` are gone. One picture cache (`Pictures`) and one file picker (`ImageDialogs`) serve songs and themes. "Seite" in the German UI now means a slide only: scrolling says "Bildschirm".

## 2026-12-13 – Help page and GitHub links (0.5.0)

- The app has a help page: the button "?" next to the settings, or F1. Topics at the left with a filter, the open topic at the right. The texts are in `src/Lyra.App/Help/de.md` and `en.md`, read by `HelpDocument` in `Lyra.Core`.
- The list of all keys moved from the flyout in the live zone to the help topic "keys". The button "All keys" opens it.
- The repo can be public: no secrets and no protected song texts in the history. The homepage footer, the settings and the help topic "About Lyra" link to the source code on GitHub.
- The code is under the MIT license (`LICENSE`). The repo is public.

## 2026-12-13 – Logo and title bar (0.4.0)

- A new logo: a lyre in teal with a gold crossbar, made with Nano Banana. The pictures are in `design/logo`. `dotnet run --project src/Lyra.Tools -- icon` makes the Windows icon, the favicon and the logo files from them. App and homepage show the light or dark logo for the mode.
- The main window draws its own title bar (ADR 0009): logo, search, navigation and the window buttons in one row of 60 px. An empty place moves the window. The maximize button keeps the snap layouts of Windows 11.
- The editor buttons for bold and italic use glyphs of the icon font. The italic "I" was clipped before.

## 2026-12-13 – Feedback round after 0.2.0 (0.3.0)

- The menu "Mehr" (···) was empty. It now builds its items before it opens: duplicate, add to a list, delete.
- The live zone lists the anchors from top to bottom, as in the text. The current anchor has an accent bar.
- Key caps show after 0.8 seconds of Alt (was 2 seconds). F1 opens the list of all keys.
- Full screen here: "Leave full screen" is in the bottom bar. The song number shows quietly at the top left. One click on a control acts at once, also while the bar fades. The bar buttons take no focus, so Space and B reach the presentation.
- "Blank" also hides the big song number (splash) and the number at the top left. A test checks that one click on "Blank" hides the text.
- A song has a mark: a note icon with the number.
- The editor uses AvaloniaEdit with syntax colours (ADR 0008). The buttons B, I and → are wider, so the italic I is visible. The remark is a text block of four lines.
- Settings: language, app mode and projector mode are segmented switches. The homepage has the same switches for language and light/dark.
- A soft background picture (light and dark, made with Nano Banana) lies behind the main window and the homepage. Panes and homepage cards are frosted glass. New tokens `surface-glass` and `surface-veil`. This replaces the Mica test.
- The homepage no longer has the section "Die Tasten im Gottesdienst".
- New screenshots.

## 2026-12-13 – Release text without the manual Pi step

- The release command no longer says "run 'lyra update' on the Pi". The workflow updates the Pi through the deploy hook. Release 0.2.0 was the first release with this path, with no manual step.

## 2026-12-13 – Key caps on Alt, full screen here, log dialog (0.2.0)

- Key caps show on the visible buttons only while Alt is held for 2 seconds (`KeyHints`, `KeyCaps`). Each key has a border, a "+" separates a combination. The always-visible legend in the live zone is now a line and a flyout with all keys. ADR 0007.
- "Full screen here" (F5): the presentation fills the screen of the main window. A mouse move shows a control bar (songs, scroll, anchors, blank) and "Leave full screen". Esc or F5 ends it.
- The mouse wheel over the preview scrolls the presentation.
- Settings show the paths with the separator of the system (`LyraPaths.Display`). The backup folder has the button "Open in Explorer".
- The log opens in a dialog with copy, reload and "Open in Explorer".
- The search option "Nur Titel" is now "Nur im Titel suchen" and has a tooltip.
- New screenshots `live-keys-*` and `here-*`.

## 2026-12-13 – Credits and "About Lyra" on the homepage

- The footer names Olivier Girard (author) and Andreas Jost (co-author, idea together with the author), and says that Claude Opus built Lyra.
- The footer link "Über Lyra" opens a dialog: who is behind Lyra, how Lyra works from the user's view (install, local data, two windows, updates, crash reports) and the technology in short.
- Checked at 375 px and on the desktop. This change goes out with 0.2.0, the first release that the deploy hook puts on the Pi.

## 2026-12-13 – A release updates the Pi

- Added the deploy hook `deploy/hook/deploy-hook.py` with `deploy-hook.service`. It runs on the Pi, behind Caddy at `/hooks/*` of the Lyra and the Blockwerk site. ADR 0006.
- `release.yml` has the step **Update the Pi**: it calls the hook with the secret `DEPLOY_HOOK_TOKEN`, waits for `lyra update` and checks the version in `/api/info`. Blockwerk has the same step (its ADR 0116).
- `lyra update` now waits up to 30 seconds for the new container, so it prints the version and not "?".
- Tested on the Pi: both hooks run the update, a wrong token gives 401, the step script finds 0.1.1 and fails for a wrong version.

## 2026-12-13 – Fix the homepage on a phone (0.1.1)

- The install section was 691 px wide on a 375 px phone, so the browser showed the whole page small. Grid columns now use `minmax(0, 1fr)`, and the command and code blocks wrap.
- On a phone, the hero shows the projector picture instead of the full app window. A note says that Lyra runs on a Windows PC.
- HTML, CSS and JS now revalidate on each load (`no-cache`), so a new version shows at once. A web test checks this.

## 2026-12-13 – Add the justfile

- Added the `justfile` with recipes for check, the app in the sandbox `.sandbox/`, the legacy import, the published EXE, a local update test, the web site, the image and the tools.
- Tested: the update test finds version 0.1.99 on `localhost:5099`.

## 2026-12-13 – Release 0.1.0 and start the site on the Pi

- Made the GitHub release `v0.1.0`. The workflow built `Lyra.exe` and the image `ghcr.io/ogirard/lyra-web:0.1.0`.
- Pi `rasparis`: installed `docker-compose.yml`, the command `lyra` and the nightly timer (03:30). The container runs on `127.0.0.1:8090`.
- `https://lyra.familiegirard.ch` serves the homepage, `/api/info` and the download. The SHA-256 value of the download matches `/api/info`.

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
