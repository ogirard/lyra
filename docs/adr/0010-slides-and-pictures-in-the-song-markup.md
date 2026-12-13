# 0010 – Slides and pictures in the song markup

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

A service sometimes needs more than the song text: a Bible verse on its own page, or a picture. An earlier proposal kept slides as separate Markdown files with panels next to the song. The owner chose a simpler model.

## Decision

A song keeps one text. Two tags extend the markup:

- `<slide name="…" />` starts a new slide. The text before the first tag is slide 1. A slide covers the slide before it in full. The name is optional.
- `<image key="img-….png" align="center" width="60%" />` is a picture on a line of its own. `align` is left, center or right. `width` is a percent of the text width or reference pixels (`480px`).

Lyra copies a selected picture into `images/` of the data folder. The key is a hash of the content, so the same picture is stored once. At start and after each change of a song or a theme, Lyra deletes the pictures that no song and no theme uses. The backup holds `images/`.

The data version stays 1. No user had data in the old format.

## Consequences

- The presentation shows one slide at a time. Anchors and scrolling work inside the slide. → and ← change the slide. The next song starts on slide 1.
- The search finds the text of all slides.
- A picture scrolls with the text. It is never higher than the text area. There is no other positioning and no text flow around a picture.
