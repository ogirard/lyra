# 0004 – Backup ZIP with a manifest

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

The owner wants a backup and restore in the app, into a folder such as OneDrive, with a design for backward compatibility.

## Decision

A backup is one ZIP file `lyra-backup-yyyy-MM-dd-HHmmss.zip` with the data files and `manifest.json`:
`format`, `formatVersion`, `createdUtc`, `appVersion`, `dataVersion`, `label`, `machine`, `counts` and a list of files with size and SHA-256.

- Readers ignore unknown fields, so a newer Lyra can add fields.
- A restore checks the hashes, makes a safety backup of the current data, and refuses a newer format or data version.
- An older backup restores, and the normal migration brings it to the current version.

## Consequences

- One format version (1) exists now. A change of the ZIP layout increases `formatVersion`.
