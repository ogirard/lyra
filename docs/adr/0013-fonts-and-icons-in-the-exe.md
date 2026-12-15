# 0013 – Fonts and icons in the EXE

Status: accepted
Date: 2026-12-15
Deciders: owner, Claude

## Context

The app took its icons from the Windows font Segoe Fluent Icons. Only Windows 11 has it, and Lyra also runs on Windows 10. The phone remote and the homepage had their own hand-made icons. Both pages named the font Inter but did not load it. The theme "Papier" needs a serif font that looks the same on each PC.

## Decision

- The EXE holds Source Serif 4 (regular, italic, bold, bold italic, OFL) as `avares://Lyra/Assets/Fonts`.
- One icon set serves all surfaces: Fluent System Icons, regular style, 20 px grid (MIT). `design/icons/icons.json` maps the names. `design/icons/build-icons.py` makes the small font `LyraIcons.ttf` (about 9 KB), `Icons.axaml` and the SVG symbols in `remote.html` and `index.html`.
- The homepage serves Inter as a variable WOFF2 file. The EXE embeds the same file for the phone remote, which has no internet access.
- The window buttons keep the Windows icon font, so they look as in each other window.
- The licence texts are next to the font files.

## Consequences

- The EXE grows by about 1.3 MB before compression.
- A new icon needs a line in `icons.json` and a run of the script. The script needs Python with fonttools and the source font. The build and the CI do not need Python.
