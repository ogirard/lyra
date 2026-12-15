# Vision

## What Lyra is

Lyra shows song texts on a projector during a church service.
One volunteer operates it on a notebook. The congregation sees the text only.

Lyra started more than 25 years ago as a hobby project of the owner. One church uses it: the MfG Menschenfischer-Gemeinde in Hunzenschwil (menschenfischer.ch). This rebuild replaces the old WinForms app.

## Goals

1. A volunteer finds and shows a song in a few seconds, by number or by text.
2. The operator moves through a song with anchors and scroll, without a look at the projector.
3. The app is one EXE. The data is one local folder.
4. The app updates itself from the owner's server, and it migrates the data without a question.
5. A crash makes a report that the user can mail to the owner.
6. The app and the homepage look calm and consistent, in German and English, light and dark.

## Guardrails

- One church, one data folder, no accounts, no cloud, no telemetry.
- The projector never shows UI, a dialog or a cursor.
- Nothing interrupts a running presentation: no update dialog, no modal message.
- Each change saves at once, and a backup exists for each day with changes.
- The real song data never goes into the repo.
- Windows 11 is the target. Other platforms are welcome when they cost nothing.

## Terms

| Term | Meaning |
|---|---|
| Song | Number, title and text |
| Anchor | A named jump target in a song text (old name: jump mark) |
| Aside | Text that people do not sing (old name: special) |
| Slide | A page of a song text. A slide covers the slide before it in full |
| Picture | An image in a song text, stored in the data folder |
| Note | A framed box in the accent colour for a short message, such as "Please stand" |
| Quote | A calm box with an accent bar and italic text, such as a Bible verse |
| Slide background | A picture behind a full slide. The theme background lies over it with a set strength (dim), so the text stays easy to read |
| Theme | Font, sizes and colours of the presentation, with a light and a dark colour set (old name: style) |
| List | A named set of songs. A song list keeps its songs in an order. A search list keeps a search and shows its current results |
| Song tag | A short label of a song, such as `#advent`. The UI calls it "Tag". It is not a markup tag |
| History | The songs shown in this session |
| Presentation | The window on the projector |
| Live zone | The part of the main window that controls the presentation |
| Phone remote | A web page on a phone in the same network that controls the presentation like the live zone |
| Presentation mode | Light or dark, for the presentation only |
| App mode | Light, dark or auto, for the main window only |
| Data folder | The folder with all user data |
| Source | The address of the server that serves updates |
