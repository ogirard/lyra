# Design direction

Status: proposal · Owner: Olivier · Date: 2026-12-13
Related: [architecture](architecture.md), [plan](plan.md)

## 1. Character

Lyra is a quiet tool for a church service. The operator is a volunteer, often under time pressure, often in a dim room.
The design must be calm, clear and warm. Nothing blinks, nothing moves without a reason.

Three words: **calm, natural, legible**.

## 2. Sources

- The church site (menschenfischer.ch) uses a sea green (`#00A88E`), white, light grey, and a large underwater photo with a school of fish in deep blue. Its font is Roboto.
- The name "Menschenfischer" (fishers of men) points to water, lake, net, shore.
- The songs speak of light, water, shepherd, morning.
- The lyre gives the app its name.

Result: a palette from a lake shore. Deep water, sea green, sand, reed, stone, morning light.

## 3. Colour (first proposal, to tune in milestone 2)

| Token | Light | Dark | Use |
|---|---|---|---|
| `surface.base` | `#F7F4EE` (sand white) | `#12191C` (night water) | Window background |
| `surface.raised` | `#FFFFFF` | `#1A2428` | Panels, cards, editor |
| `surface.sunken` | `#EEE9DF` | `#0D1316` | Lists, wells |
| `line.soft` | `#DDD6C8` | `#2A373C` | Borders, dividers |
| `text.strong` | `#1E2A2E` | `#ECE7DC` | Titles, song text |
| `text.normal` | `#3D4B50` | `#C3C9C6` | Body |
| `text.quiet` | `#7A857F` | `#8A9794` | Hints, meta |
| `accent.base` | `#1F7A6C` (lake green) | `#4DB8A4` | Primary action, selection, live state |
| `accent.soft` | `#DCEDE8` | `#1C3A36` | Selected row, hover |
| `warm.base` | `#B98A4A` (reed) | `#D6A965` | Number highlight, anchor marks |
| `danger.base` | `#A9483A` (clay) | `#D9786A` | Delete, errors |

Rules:

- The church green is the base of the accent, but darker and less loud, so that it works on large areas.
- One accent only. The warm tone is for small marks.
- Text contrast is 4.5:1 or more in both modes. A test checks the token pairs.
- No pure black and no pure white in the app. The presentation can use both.

## 4. Type

- UI: one humanist sans with good German and English coverage, embedded in the EXE. Candidates: Source Sans 3, Inter, IBM Plex Sans.
- Song titles and the presentation title: a calm serif as an option. Candidates: Source Serif 4, Literata.
- Song text in the presentation: the sans, medium weight, large line height (about 1.35). The theme can select another font.
- Song numbers: tabular figures, so that a list of numbers lines up.
- All fonts have an open licence (OFL) and go into the EXE: Inter for the app and the sans themes, Source Serif 4 for the theme "Papier". The font list of the theme editor shows these two first. The homepage and the phone remote load Inter from their own server.
- Text and icons have grey edges (no ClearType). Coloured edges show on a projector and on thin icon lines.
- Icons: one set for the app, the phone remote and the homepage, the Fluent System Icons (regular, 20 px grid, MIT). `design/icons/icons.json` lists them, and `design/icons/build-icons.py` makes the icon font, `Styles/Icons.axaml` and the SVG symbols of both pages. Sizes: 20 px, 16 px in dense rows, 24 px for the song step. Only the window buttons use the Windows icon font. ADR 0013. No emoji and no text symbol stands in for an icon.

## 5. Layout of the app

One window, three zones. No tabs for the main tasks.

```
+------------------------------------------------------------------+
|  [ Search: number or text ............ ]        Lists  Themes  ⚙ |
+----------------------+-------------------------+-----------------+
|  Results / all songs |  Song (preview or edit) |  Live           |
|  12   Title          |                         |  [projector     |
|  13   Title          |  Title                  |   preview]      |
|  14   Title   ●live  |  text …                 |  Anchors 1 2 3  |
|                      |                         |  ◀ prev  next ▶ |
+----------------------+-------------------------+-----------------+
```

- The search field has the focus at start. Number + Enter shows a song. This path needs zero mouse moves.
- The live zone is always visible while a song is on show. It shows exactly what the projector shows.
- The editor toolbar has three labelled groups: Format (refrain, aside, bold, italic, indent), Navigation (slide, anchor) and Insert (image, background, note, quote). Format marks change how text looks. Navigation marks are jump targets of the live zone.
- The theme editor starts in a view mode: "Bearbeiten", then "Abbrechen" or "Speichern". The preview follows each change. The colour circle opens a colour picker. Each mode has its own colours and background picture.
- The projector window on a PC with one screen is a normal window (1280 × 720 at first, then its last place). It shows the full screen controls on a mouse move, with "Vollbild öffnen" in place of "Vollbild beenden". A projector screen never shows controls.
- The live header has a dot and a switch "Vollbild | Beamer (Fenster) | Aus". The switch shows only while a song is live. The dot is an empty ring without a song, red while a song is live, and red with a soft pulse plus a red "Live" while a window shows the song.
- The lists pane shows all lists at the top, each with an icon for its kind and a count. The selected list is below, with its name as a large field. Song tags are round badges in the accent colour.
- The user drags the gaps between the three columns. The left column is 240 to 560 px, the live zone 320 to 720 px, the middle at least 360 px. The settings keep both widths.
- Editor, themes and settings open in the middle zone or as a side sheet. No pile of dialogs.
- Spacing on a 4 px grid, generous. Corners 6 px. Borders thin. Shadows almost none.
- Motion: 150 to 250 ms, ease out. Scroll in the presentation is the only larger motion.
- Each action has a key. The key caps on the buttons show only while the user holds Alt for 0.8 seconds (as in Blockwerk). They fade in over 120 ms and do not move the layout. A cap shows only on a control that is visible and enabled. ADR 0007. The live zone shows no key hint. The help topic "keys" lists the keyboard shortcuts.
- F1 opens the help: a wiki-style page with topics at the left and a filter. The button "?" next to the settings opens it too. The list of all keys is the help topic "keys".
- A switch with two or three fixed options (language, app mode, projector mode) is a segmented switch: all options are visible, the chosen one is filled. The homepage uses the same form.
- A song has a mark: a note icon and the number on a warm ground. Lists show the note small in front of the number.
- A soft picture lies behind the main window and the homepage (`design/backgrounds/bg-light.jpg`, `bg-dark.jpg`). A veil of the base colour (`surface-veil`) calms it. Panes and homepage cards are frosted glass (`surface-glass`), so the picture shines through a little.
- The live zone has two sections below the move buttons. "Style" holds the theme and the switch for light or dark (sun and moon). "Presentation" holds hide text, controls and stop. Each control is 36 px high. The phone remote has the same sections.
- The icon of "hide text" is an empty projection screen, and the icon of "show text" is a screen with text. The icon of "controls" is a screen with a bar at the bottom, because it switches that bar.
- The box of slides and anchors has room for three anchors, so that the buttons below keep their place from song to song. A song without anchors shows "No anchors" in the box.
- In a low window, the preview of the live zone gets smaller, so that the buttons stay in view.
- The controls of full screen are acrylic: `surface-acrylic` over a soft copy of the song. The copy follows each draw of the song. The bar names the song with its mark (note and number on a warm ground) and the title. Nothing covers the song text at the top.
- A colour token with alpha uses the web form `#RRGGBBAA` in `tokens.json`. The generator writes `#AARRGGBB` for Avalonia.
- A key cap has a border and a deeper bottom edge. A muted "+" separates the caps of a combination (`Ctrl` + `F`), a muted "/" separates alternatives.

## 6. Presentation themes

- A theme has a light and a dark colour set. The operator selects the mode for the presentation, independent of the app mode.
- Built-in themes "Nacht" (warm white on deep blue-black, no title), "Papier" (dark ink on warm white, serif, number and title with an accent bar) and "See" (soft light text on deep green-blue, title band). Each has a soft vertical gradient. Each data folder has them, also after a legacy import. The operator can change them but not delete them. "Reset" in the theme editor restores the shipped state.
- The text fades out softly at the top and the bottom edge of the text window. A title band has a thin accent line below it.
- A note is a rounded box with an accent tint and a thin accent frame. A quote is a rounded box with a faint tint, an accent bar at the left and italic text. A refrain bar runs without a gap over the full block.
- A slide background covers the full slide. The theme ground lies over it with the strength `dim`.
- Unsung text shows smaller, italic, in `text.quiet` of the theme.
- A refrain shows with a thin accent line at the left and a small indent, or in bold. The theme selects which.
- The title bar is optional (number and title, title only, none).
- A song change uses a short cross-fade. The blank screen fades to the theme background, not to hard black, unless the theme says black.

## 7. Homepage

- One page, same tokens, same fonts, light and dark (follows the browser, with a switch), German and English.
- Sections: what Lyra is, three screenshots (library, live control, projector), install in three steps, import of old data, version and download.
- Screenshots come from the real app through headless rendering with the sample songs, in both modes and both languages.

## 8. Icon

A flat lyre in teal with a gold crossbar (`design/logo/lyra-logo-light.png` for light surfaces, `lyra-logo-dark.png` for dark ones). The Windows icon puts the light logo on a sand-white rounded square. The `icon` command makes all sizes from these pictures.

The main window has no Windows title bar. Its top row is the title bar: the logo (36 px) and "Lyra" at the left, the search in the middle, the navigation and the window buttons (46 × 36 px) at the right. See ADR 0009.
