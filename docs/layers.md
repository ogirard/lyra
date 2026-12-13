# Layers (proposal for M8)

Status: replaced by [specs/slides-and-panels.md](specs/slides-and-panels.md) on 2026-12-13.

## Goal

The base presentation shows the song. A layer adds one more thing next to it or on top of it: a translation, a picture, or a Bible verse. The operator turns a layer on and off during the service with one key or one click. The congregation never sees a menu.

## Terms

| Term | Meaning |
|---|---|
| Layer | One item that the projector can show in addition to the song: translation, picture, verse. |
| Region | A place on the projector: base, right column, overlay band, full screen. |
| Placement | The region and the size of a layer. |

## Regions

```
+------------------------------------------------+   +------------------------------------------------+
| title band                                     |   | title band                                     |
+------------------------------+-----------------+   +------------------------------------------------+
|                              |                 |   |                                                |
|  base: the song text         |  right column:  |   |  base: the song text                           |
|                              |  translation    |   |                                                |
|                              |  or picture     |   +------------------------------------------------+
|                              |  (30 to 45 %)   |   |  overlay band: a verse or a short note         |
+------------------------------+-----------------+   +------------------------------------------------+

+------------------------------------------------+
|                                                |
|  full screen: a picture or a verse             |
|  (the song waits behind it, Esc returns)       |
|                                                |
+------------------------------------------------+
```

The layout engine already places the song in regions of a 1080 pixel frame (title band and text area). A right column makes the text area narrower. The text then wraps again. An overlay band covers the lower part and the scroll stops above it.

## Kinds of layers

1. **Translation.** A second song text, linked to the song. The import of the old data puts the three old translations as a block with the anchor «Übersetzung (xx)» into the song text. With layers, a translation becomes a text of its own. It scrolls with the song: an anchor in the song finds the anchor with the same name in the translation.
2. **Picture.** An image from the data folder (`images/`). Fit or fill. Useful for a slide with the sermon title or a photo.
3. **Verse.** A short text with a reference, typed in the live zone or prepared in a list. Lyra stores no Bible text (copyright). The operator pastes the text.

## Data (draft)

```json
{
  "layers": [
    { "id": "…", "kind": "translation", "songId": "…", "language": "en", "text": "…" },
    { "id": "…", "kind": "picture", "image": "sermon-2027-01-10.jpg", "fit": "contain" },
    { "id": "…", "kind": "verse", "reference": "Psalm 23,1", "text": "…" }
  ]
}
```

- A new file `layers.json` and data version 2, with a migration that moves the translation blocks out of the song texts (optional, owner decides).
- A list entry can hold a layer as well as a song, so that a service plan holds the pictures too.
- The theme gets a placement for each region (size of the right column, height of the overlay band) and a text style for layers.

## Operation

| Key | Action |
|---|---|
| L | Show or hide the right column (the translation of the song, if one exists) |
| V | Show or hide the overlay band |
| F | Show the selected picture or verse full screen. Esc returns to the song. |

The live zone gets a row «Layers» with the layers of the current song and of the current list entry.

## Questions for the owner

1. Translation: keep it inside the song text (as now) or move it to a layer of its own with a migration?
2. Which region for a translation: the right column, or a second line under each line of the song?
3. Pictures: only in lists, or also free from a folder during the service?
4. Verse: is a typed text enough, or is a Bible source with a licence necessary?

## Effort (rough)

- Regions in the layout engine and the canvas: 1 to 2 days.
- Layer data, migration and editor: 2 to 3 days.
- Live zone and keys: 1 day.
