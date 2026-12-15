# 0012 – Panels and slide backgrounds in the song markup

Status: accepted
Date: 2026-12-15
Deciders: owner, Claude

## Context

The owner wants more ways to shape a slide: a box for a message, a box for a Bible verse, and a picture behind the text. The old Lyra songs must import and look as before. The editor must keep format marks and navigation marks apart.

## Decision

Three tags extend the markup. All old tags keep their meaning.

- `<note>…</note>` is a panel in the accent colour with a thin frame.
- `<quote>…</quote>` is a calm panel with an accent bar at the left. Its text is italic.
- `<background key="img-….jpg" dim="60" />` is a picture behind the full slide. It stands on a line of its own and holds for the slide that contains it. `dim` is the percent of the theme ground that lies over the picture (0 to 100, default 60). A bad value gives the default.

Note and quote are run styles (`RunStyle.Note`, `RunStyle.Quote`), the same as refrain. The layout engine joins the lines of one panel into a block (`LaidOutBlock`). The slide holds its background (`Slide.Background`). The picture store and the clean-up treat a background key the same as a picture key.

A theme colour set has the new optional field `backgroundEnd`. With a value, the ground is a vertical gradient from `background` to `backgroundEnd`.

The data version stays 1. The new tags and the new field are optional. An older Lyra shows an unknown tag as text and ignores the unknown field.

## Consequences

- The veil uses the theme ground, so a background becomes darker in the dark mode and lighter in the light mode. The text colour of the theme stays correct in both modes.
- The editor toolbar has three groups: Format, Navigation, Insert.
- A data folder keeps its stored built-in themes. The new look of "Nacht", "Papier" and "See" comes with "Reset" in the theme editor, or with a new data folder.
- A song with the new tags does not look correct in a Lyra before this version. A downgrade is not a supported path.
