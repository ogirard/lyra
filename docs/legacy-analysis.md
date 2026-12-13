# Legacy analysis: Lyra 2 (WinForms)

Source: `X:\home\lyra-legacy` (repo `ogirard/lyra`, .NET Framework 4.8, WinForms, Infragistics, Lucene.Net).
Data: `X:\home\lyra-legacy\current-data` (the real data of the church, not in this repo).
Date of analysis: 2026-12-13.

This document records how the old app works and how people use it. It is the input for the rebuild.
File references point into `lyra-legacy/LyraShell/`.

## 1. Purpose

A volunteer operates a notebook during a church service. The notebook shows the control window.
A projector (second screen) shows the song text to the congregation.
The operator finds a song by its number or by a text fragment, shows it, and moves through the text while people sing.

## 2. Data

All data is in the folder `store\` next to the EXE. The app loads all songs into memory at start.
Edits stay in memory until the operator selects "Übernehmen!" (Ctrl+S). Each save makes a local git commit in `store\`.

### 2.1 `lyrasongs.xml`

```xml
<lyra ver="1.7-3" date="2005/04/02" stylesref="lyrastyles.xml">
  <Songs>
    <Song id="s0004" trans="" zus="" style="">
      <Number>4</Number><Title>…</Title><Text>…</Text>
    </Song>
  </Songs>
  <Translations>
    <Translation id="t0001" lang="en" unform="no"><Title>…</Title><Text>…</Text></Translation>
  </Translations>
</lyra>
```

| Item | Meaning |
|---|---|
| `Song/@id` | `s` + number with 4 digits. 4 songs have an id that differs from the number. |
| `Song/@trans` | Comma-separated translation ids, or empty. |
| `Song/@zus` | Remark. Empty on all songs in the real data. |
| `Song/@style` | GUID of a style. Empty or absent means "default style". All real songs use the default. |
| `Number` | Song number, 1 to 9999. Unique. |
| `Text` | Text with markup tags as escaped literal text. Line end is `\n`. |
| `Background`, `FontColor` | Old child elements. The loader ignores them. |

The file has an inline DTD. The old code needs it. The new import must accept it and must not load external entities.

### 2.2 `lyrastyles.xml`

`<Style id="GUID" name isdefault="yes|no">` with:

- `Foreground`: `color` (#rrggbb), `font`, `fontsize` (pt)
- `Background`: `color`, `image` (`uri`, `transparency` 0-100, `scale` yes/no)
- `Title mode="NumberAndTitle|TitleOnly|None"`: `Foreground` (`color`, `font`, `fontsize`), `Background` (`color`)

Fallbacks for empty values: text black, background white, title colour SteelBlue, title font = text font + 2 pt.

### 2.3 `lists.xml`

`<List>` with `Title`, `Author`, `Date` (yyyy/MM/dd) and `Songs` (ordered, comma-separated song ids, duplicates possible).

### 2.4 Numbers from the real data

| Fact | Value |
|---|---|
| Songs | 1093, numbers unique, in blocks (1-421, 1001-1050, 2000-2123, 3001-3151, 4001-4082, 5026-5555, 6001-6111, 7001-7090, 8000-8016, 9003-9999) |
| Text size | Average 855 characters and 25 lines. Maximum 5680 characters and 215 lines. |
| Styles | 7. Default: "Weiss auf Schwarz gross Mai 25" (white on black, Arial 32, no title). |
| Lists | 6: one empty "Standard" and 5 saved histories (8 to 12 songs each). |
| Translations | 3 (on songs 415, 1003, 3004). |
| `<special>` | 3335 uses in 229 songs |
| `<jumpmark>` | 2009 uses in 491 songs |
| `<refrain>` | 886 uses in 415 songs (2 more close tags than open tags) |
| `<b>`, `<i>` | 89 and 34 uses (3 `<b>` not closed) |
| `<pN>` indent | 6 uses in 1 song |
| `<pagebreak />` | 0 uses |
| Most used jump mark names | Anfang 163, Englisch 146, Strophe 2 133, Deutsch 115, Strophe 3 100, Refrain 96, Strophe 1 86, Mundart 61 |
| Trailing blank lines | 549 songs end with many blank lines, so that the last verse can scroll to the top. |

## 3. Song text markup

| Tag | Display |
|---|---|
| `<refrain>…</refrain>` | Mode "fett" (in use): block in bold. Mode "normal": label "Refrain:" and indent. |
| `<special>…</special>` | A second font (italic). Used for text that people do not sing, mostly the German meaning below a foreign line. |
| `<b>`, `<i>` | Bold, italic. |
| `<pN>…</pN>` | Block indent of N pixels. |
| `<pagebreak />` | Splits the text into a left and a right column. Not used. |
| `<jumpmark name="X" />` | Invisible anchor. See section 4.3. |

Tabs and blank lines are kept. 59 songs use tabs, mostly before "(2x)".

## 4. Presentation

### 4.1 Window

- One window, no border, top-most, full bounds of the selected screen (primary or secondary).
- A centred panel with a 3:2 ratio holds the title bar (number and title, per style) and the text.
- The text is one continuous block. There are no slides. The operator scrolls line by line or jumps.
- A thin indicator at the right edge shows which part of the text is visible.
- Option: show the song number large for N seconds before the text.
- Ctrl+B shows a black screen.

### 4.2 Keys in the presentation window

| Key | Action |
|---|---|
| Esc | Close |
| Ctrl+B | Black screen on/off |
| PageUp | Next song in the source list (wraps) |
| PageDown | Previous song (wraps) |
| Up, Down | Scroll one line |
| Left, Home | Scroll to top |
| Right, End | Scroll to end |
| T, U | Next translation, original text |
| F3 to F8 | Open a configured file or picture folder |
| F9 | Show which songs PageUp and PageDown load |

Note: PageUp loads the next song. This direction is the opposite of most presenter remotes.

### 4.3 Anchors (jump marks)

- The author puts `<jumpmark name="Strophe 2" />` at any position in the text.
- The remote control panel lists the anchors of the song on show. A double-click scrolls the presentation to that anchor.
- The presentation window itself has no key for anchors.
- People use anchors for two things: song structure (Anfang, Strophe N, Refrain) and language blocks (Englisch, Deutsch, Mundart).

### 4.4 Remote control panel

Docked at the bottom of the main window, also as a floating window (Ctrl+R). It shows:

- number and title of the song on show, and since when
- the source ("Alle Lieder", "Suche nach 'x'", "Liste 'x'", "History")
- next and previous song with buttons
- buttons for line up, line down, top, end
- a copy of the scroll indicator
- the list of anchors

### 4.5 Next and previous song

The presentation remembers the list that started it (search result, all songs, a list, the history).
Next and previous move in that list and wrap at the ends.

## 5. Main window

Three tabs, each with a song list at the left and a text preview at the right.

1. **Suche**: search box, "Nur Titel", sort order, and a "Quick View" number field (number + Enter shows the song).
2. **Alle Lieder**: all songs with show, new, edit, delete.
3. **Listen**: named lists with order, add by number, remove, show.

Double-click or Enter on a song starts the presentation.

### 5.1 Search

- Runs 250 ms after the last key press.
- A word that is an integer finds the song with that exact number. These hits come first and have a highlight.
- Each other word is a prefix search in title (weight 5), text (3) and number (2). Words combine with OR.
- Text in double quotes is a phrase.
- Sort by relevance (default), number or title.

### 5.2 Lists and history

- A list has a title, an author and a date. The operator can import and export a list.
- The history holds the songs shown in this session. The operator can save it as a list ("History vom Sonntag, 09.02.2020").
- The real data shows little use: 5 saved histories in 6 years.

## 6. Styles

A style sets font, size, colours, background image, and the title bar mode.
There is one global default style. A song can select another style, but no real song does.
The style editor has new, copy, delete, set as default, and a live preview.

## 7. Translations

- A translation belongs to one song and has a title, a text, a language and a flag "unformatted".
- Key T cycles the translations in the presentation. Key U returns to the original.
- With "use right window" on, the original stays in the left half and the translation shows in the right half.
- The real data has 3 translations. People put the languages into one text and separate them with anchors.
  They also use `<special>` for the meaning of a line.

Conclusion: the translation feature is almost not in use. Anchors and `<special>` do its job.

## 8. Other features

| Feature | State |
|---|---|
| Options: fonts, refrain mode, write protection, number splash, F-key files | In use |
| "Präsentationsmodus" (F12): cover the primary screen behind the main window | In use (unknown how much) |
| Picture viewer for a folder (F3 to F8) | Unknown |
| Password for the write protection option | Weak, stored as text |
| Import and export (XML, LTX, text, HTML site, Pocket PC) | Mostly dead |
| Update of the song file from a server | Dead (server is gone) |
| Favorites, debug console, help file, print songbook | Dead |
| Crash handler | Copies the log file to the desktop |

UI language is German only.

## 9. Known defects of the old app

- A new song loses a non-default style after a restart.
- Quick load by number fails for the 4 songs whose id differs from the number.
- Key T on a song without a translation divides by zero.
- An anchor name with a non-ASCII character can stop the display (inferred).
- Two options swap their values on save.
- Unbalanced `<refrain>` and `<b>` tags exist in the data. The import must repair them.

## 10. What the rebuild must keep

1. Fast search by number and by text from one field.
2. One continuous text for each song, with scroll and anchors. No slides.
3. The control stays on the primary screen. The projector shows text only.
4. Refrain, unsung text, bold, italic, indent, tabs.
5. Themes with a default, and an optional theme for each song.
6. Lists and a session history.
7. A lossless import of the three legacy files.
