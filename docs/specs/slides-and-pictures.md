# Slides and pictures

Decision: [ADR 0010](../adr/0010-slides-and-pictures-in-the-song-markup.md).

## Markup

```
Text of slide 1
<slide name="Psalm 23" />
<anchor name="Vers 1" />Text of slide 2
<image key="img-7f3a9c2d41e0b866.png" align="center" width="60%" />
```

| Tag | Rule |
|---|---|
| `<slide />`, `<slide name="X" />` | On a line of its own. A tag at the very start names slide 1. Styles end at a slide tag. |
| `<image key="K" align="A" width="W" />` | On a line of its own. Without a key, the parser drops the tag. `align`: left, center (default), right. `width`: `60%` (1 to 100) or `480px` (1 to 4000, in the 1080 reference frame). Default 100%. |

## Presentation

| Action | Key | Live zone | Full screen bar |
|---|---|---|---|
| Next, previous slide | Right, Left | Slide row above the anchors | Arrow buttons with "2 / 3" |
| Next, previous song | PageDown, PageUp | unchanged | unchanged |

- A slide change fades the text in, as a new song does. The number splash shows on slide 1 only. Blank hides all slides.
- A picture keeps its aspect ratio. Its width is capped at the text width and its height at the text area height.
- The slide row shows the name of a slide, or its number when it has no name.

## Editor

- The button "Slide" inserts `<slide />` at the start of the line. The button "Image" opens the file picker, copies the picture and inserts the tag.
- A double click on an image tag opens a preview of the picture.
- The preview at the side shows the slide of the caret.

## Data

- `images/` holds the pictures of songs and the backgrounds of themes. The file name is the key: `img-` and 16 hex digits of the SHA-256 of the content, then the extension.
- Clean-up: at start and after each change of songs or themes. A picture imported in this session stays until the next start, because an open editor can still use it.
