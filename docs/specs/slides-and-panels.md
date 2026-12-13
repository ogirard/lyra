# Slides and panels (proposal for M8)

Status: proposal, 2026-12-13. The owner decides before any code. This proposal replaces [layers.md](../layers.md).

## Goal

The base presentation shows the song. Lyra can also show prepared content:

- next to the song, in a **panel** (right column or a band at the bottom), for example a translation, the order of the service or a picture,
- instead of the song, as a **slide** on the full screen, for example a welcome, the sermon title, a notice or a photo.

The content is Markdown with pictures. It lives in the data folder, so it is part of every backup and of a synchronised folder.
The congregation never sees a menu. The operator changes panels and slides with one key or one click.

## Terms

| Term | Meaning |
|---|---|
| Slide | One Markdown file with optional pictures. It can show full screen or in a panel. |
| Panel | A region next to the song: the right column or the bottom band. It shows one slide. |
| Layout | Which regions the projector shows now: song only, song with a panel, or a slide full screen. |
| Media | A picture in the data folder that a slide or a theme uses. |

One slide can show in all regions. The renderer fits it to the size of the region. So a "Welcome" slide works full screen before the service and in the right column during the first song.

## Regions

All regions are parts of the 1920 x 1080 reference frame of the theme. The canvas scales the frame to the screen, as today.

```
A  song only (today)                    B  song + right column
+----------------------------------+    +----------------------+-----------+
| title band                       |    | title band           |           |
+----------------------------------+    +----------------------+  panel    |
|                                  |    |                      |  (30-45%) |
|  song text                       |    |  song text           |  slide    |
|                                  |    |  (wraps again)       |           |
+----------------------------------+    +----------------------+-----------+

C  song + bottom band                   D  slide full screen
+----------------------------------+    +----------------------------------+
| title band                       |    |                                  |
+----------------------------------+    |  # Willkommen                    |
|  song text                       |    |  ![](media/kirche.jpg)           |
|  (scroll stops above the band)   |    |                                  |
+----------------------------------+    |  the song waits behind it        |
|  band: one or two lines          |    |                                  |
+----------------------------------+    +----------------------------------+
```

- B: the text area of the song gets narrower, and the text wraps again. The theme sets the width of the column (30 to 45 %).
- C: the band covers the lower part. The theme sets its height (12 to 25 %). Good for a short note, a verse reference or a translation of one line.
- D: the slide covers the screen. The song stays live behind it, at the same position. Esc or the same key returns to the song.
- "Blank" (B) hides all regions together.

## Slide content: Markdown

A slide is a small Markdown file. Lyra supports a fixed part of Markdown, so that every slide looks calm and readable from the back row.

| Markdown | Result |
|---|---|
| `# Title`, `## Subtitle` | Headings in the title font of the theme |
| Paragraph text | Body text in the text font of the theme |
| `- item` | Bullets with the accent colour |
| `**bold**`, `*italic*` | Bold, italic |
| `> text` + `> — Psalm 23,1` | A quote with its reference, larger and centred |
| `![alt](media/name.jpg)` | A picture. Alone on a slide it fills the region (contain). |
| `![alt](media/name.jpg){fill}` | A picture that covers the region (cover), as a background |
| `---` | A page break: one file holds more than one page. The live zone shows "1 / 3". |

Not supported: tables, links, HTML, code blocks, font sizes and colours. The theme sets all sizes and colours. A slide has no colour of its own, so it fits the light and the dark mode.

The front matter (optional) holds the settings of a slide:

```markdown
---
title: Willkommen
align: center        # left | center
background: media/kirche-aussen.jpg
backgroundOpacity: 0.35
---
# Willkommen im Gottesdienst

Heute mit Taufe von **Lena**.
```

Text larger than the region scales down to a minimum size, then scrolls like a song (Up, Down, Space).

## Data

New in the data folder (data version 2):

```
data/
  lyra.json            "dataVersion": 2
  songs.json
  themes.json
  lists.json           entries can be songs or slides
  slides.json          index: id, title, file, tags, created, changed
  slides/
    willkommen.md
    predigt-2027-01-10.md
  media/               all pictures: slides and theme backgrounds
    kirche-aussen.jpg
```

- `slides.json` is the index, so that the search finds slides fast. The Markdown files are the content, so a person can read and change them with any editor.
- File names come from the title (lower case, hyphens, unique). A rename in Lyra renames the file and keeps the id.
- `media/` replaces `images/`. The migration moves the theme background pictures and changes the paths in `themes.json`.
- A picture that Lyra imports (drag and drop, paste, "Choose picture …") is copied into `media/`. Lyra scales a picture larger than 3840 px down and keeps JPEG and PNG. A picture with the same content gets the same file (SHA-256), so no duplicates.
- A list entry becomes `{ "kind": "song", "songId": "…" }` or `{ "kind": "slide", "slideId": "…" }`. The migration converts `songIds`.
- The backup takes all files in `slides/` and `media/` with their hash in the manifest. Restore checks them as today.
- A theme gets the regions and the slide styles: width of the right column, height of the band, heading and body size for slides.

Migration step 1 → 2 has a test with a data folder of version 1, as the rule for format changes requires. A patch release never contains this change.

## Panels for a song

A song can name its default panel:

- `panelSlideId`: this slide shows in the panel when the song starts, for example a translation or the verses of a psalm.
- The import of the old data can move the blocks "Übersetzung (xx)" into a slide each and link them (owner decides, see questions).
- A translation slide can follow the song: when the song jumps to the anchor "Strophe 2", the slide jumps to the heading "Strophe 2" if it has one.

## Operation in the live zone

The live zone gets a row "Slides" under the anchors:

- The panel slide of the song and the slides of the current list, as small buttons.
- A click shows the slide in the panel. Shift+click shows it full screen.
- The preview shows the whole projector picture, with the panel.

| Key | Action |
|---|---|
| P | Show or hide the panel (right column or band, as the theme sets) |
| F | Show the selected slide full screen. F or Esc returns to the song. |
| Ctrl+→, Ctrl+← | Next, previous page of the slide (pages with `---`) |
| 1 to 9 | Anchors of the song (unchanged) |

In a list, Next (PgDn) also goes to a slide entry. A slide entry in a list shows full screen.

## Editing

- A new section "Slides" next to "Songs" and "Lists": a list of slides with a search, the editor in the middle, and the live zone at the right.
- The editor is the AvaloniaEdit editor of the songs, with Markdown colours and a toolbar: heading, bold, italic, bullet, quote, picture, page break.
- Next to the text: a live preview in the three sizes (full screen, right column, band), in light and dark mode.
- "Try live" shows the slide on the projector without saving, as for songs.

## Effort (rough)

| Part | Days |
|---|---|
| Regions in the layout engine and the canvas (B, C, D), keys, blank | 2 |
| Markdown renderer for the canvas (Markdig parser, own drawing), fit and scroll | 3 |
| Data version 2: slides, media, list entries, migration, backup, tests | 2 |
| Slides section with editor, preview and picture import | 3 |
| Live zone row, list entries, help topic, screenshots | 1–2 |
| Total | 11–12 |

A first step with value on its own: D (slide full screen) with Markdown and pictures, plus slide entries in lists. About 6 days.

## Library

[Markdig](https://github.com/xoofx/markdig) (BSD-2-Clause) parses the Markdown. Lyra draws the result itself on the canvas, so that a slide uses the same fonts, colours, scaling and animation as a song. An ADR records this choice.

## Questions for the owner

1. Panel position: right column only, bottom band only, or both (set in the theme)?
2. Translations: keep them in the song text, or move them into slides with a migration?
3. Pictures: only in slides, or also a quick "picture full screen" from a folder during the service?
4. Do slides need their own theme, or do they always use the theme of the current song (or the default theme)?
5. First step: slide full screen and slides in lists (about 6 days), or all at once (about 12 days)?
