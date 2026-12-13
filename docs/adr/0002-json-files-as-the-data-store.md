# 0002 – JSON files as the data store

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

One church uses Lyra on one notebook, with about 1100 songs. Users back up the data folder by hand, for example in OneDrive. The data format must migrate automatically.

## Options

1. SQLite. Strong queries, but a binary file is hard to read, to compare and to sync.
2. One JSON file for each song. Many small files, slow to sync.
3. A few JSON files: `songs.json`, `themes.json`, `lists.json` and `lyra.json` with the data version.

## Decision

Option 3. The full data is about 1 MB and fits in memory. The search runs in memory. Each change writes the file at once with an atomic replace.

## Consequences

- `lyra.json` holds `dataVersion`. Migrations run in order on the JSON documents in memory, after a backup (architecture, section 4.1).
- A damaged file stops the start with a clear message. The app changes nothing and points to the automatic backups.
- A daily backup before the first change of a day keeps the last 30 days.
