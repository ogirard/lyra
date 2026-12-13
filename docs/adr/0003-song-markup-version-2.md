# 0003 – Song markup version 2

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

The old app stores song texts with tags such as `<refrain>`, `<special>`, `<b>`, `<pN>`, anchors and page breaks. The real data has unbalanced tags and old elements.

## Decision

The new markup has a small set of tags: `<anchor name="…" />`, `<refrain>`, `<aside>` (text that nobody sings, old `<special>`), `<b>`, `<i>` and `<indent n="N">` (old `<pN>`). `<pagebreak />` goes away, because the text scrolls.

- The parser accepts the old tags, repairs unbalanced tags and never fails.
- The writer is canonical and idempotent: parse, then write, gives the same text again.
- A test imports all 1093 real songs (when the data is on the machine) and checks that anchors and list entries stay.

## Consequences

- The editor shows the markup as text with a toolbar and a live preview.
- The renderer, the search and the import share one document model (`SongDocument`).
