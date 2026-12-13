# 0008 – AvaloniaEdit for the song editor

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

The song text is markup (`<refrain>`, `<aside>`, `<anchor />`, `<b>`, `<i>`). In a plain text box, the tags and the text look the same. The owner wants syntax colours in the editor.

## Options

1. A plain `TextBox` with a coloured copy of the text behind it. Wrap, scroll and caret must stay in step. This breaks easily.
2. AvaloniaEdit (MIT, by the Avalonia team). Version 12.0.0 supports Avalonia 12. A line transformer colours the text.
3. No colours.

## Decision

Option 2. `MarkupHighlighter` in `Lyra.Core` finds the tags and the styled parts. A test checks it. `MarkupColorizer` in the app colours them with the design tokens: tags quiet, anchors warm, bold, italic, refrain in the accent colour, asides quiet and italic. The toolbar changes the text through the document, so one undo step undoes a toolbar action.

## Consequences

- One more package in the EXE (about 1 MB).
- The editor text is not a binding. The view copies the text to the view model and back.
- The data format does not change.
