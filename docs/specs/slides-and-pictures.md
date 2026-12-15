# Slides and pictures

Decisions: [ADR 0010](../adr/0010-slides-and-pictures-in-the-song-markup.md), [ADR 0012](../adr/0012-panels-and-slide-backgrounds.md).

## Markup

```
Text of slide 1
<slide name="Psalm 23" />
<anchor name="Vers 1" />Text of slide 2
<image key="img-7f3a9c2d41e0b866.png" align="center" width="60%" />
<slide name="Welcome" />
<background key="img-1c0de5a7b2f49d33.jpg" dim="60" />
<quote>A verse</quote>
<note>Please stand.</note>
```

| Tag | Rule |
|---|---|
| `<slide />`, `<slide name="X" />` | On a line of its own. A tag at the very start names slide 1. Styles end at a slide tag. |
| `<image key="K" align="A" width="W" />` | On a line of its own. Without a key, the parser drops the tag. `align`: left, center (default), right. `width`: `60%` (1 to 100) or `480px` (1 to 4000, in the 1080 reference frame). Default 100%. |

| `<background key="K" dim="N" />` | On a line of its own, at any place in its slide. The writer puts it after the slide tag. Without a key, the parser drops the tag. `dim`: 0 to 100, default 60. A second tag in the same slide replaces the first. |
| `<note>`, `<quote>` | Around text, as `<refrain>`. Lines of one panel that follow each other make one box. An empty line inside the tag stays in the box. |

## Presentation

| Action | Key | Live zone | Full screen bar |
|---|---|---|---|
| Next, previous slide | Right, Left | Slide row above the anchors | Arrow buttons with "2 / 3" |
| Next, previous song | PageDown, PageUp | unchanged | unchanged |

- A slide change fades the text in, as a new song does. The number splash shows on slide 1 only. Blank hides all slides.
- A picture keeps its aspect ratio. Its width is capped at the text width and its height at the text area height.
- A slide background fills the slide (cover). The theme ground lies over it with `dim` percent. A theme background picture does not show on such a slide.
- A note box and a quote box are as wide as the text column. They scroll with the text.
- The slide row shows the name of a slide, or its number when it has no name.

## Editor

- The button "Slide" inserts `<slide />` at the start of the line. The button "Image" opens the file picker, copies the picture and inserts the tag.
- The button "Background" opens the file picker, copies the picture and inserts the tag after the slide tag of the caret. It replaces a background tag that the slide has.
- The buttons "Note" and "Quote" wrap the selected lines.
- A double click on an image tag or a background tag opens a preview of the picture.
- The preview at the side shows the slide of the caret.

## Data

- `images/` holds the pictures of songs and the backgrounds of themes. The file name is the key: `img-` and 16 hex digits of the SHA-256 of the content, then the extension.
- Clean-up: at start and after each change of songs or themes. A picture imported in this session stays until the next start, because an open editor can still use it.
