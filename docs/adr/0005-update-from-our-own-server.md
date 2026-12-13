# 0005 – Update from our own server

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

The owner runs Blockwerk with a container on a Raspberry Pi, built by GitHub. Lyra must use the same pattern: a homepage, a first install, and an update check at each start.

## Decision

- The image `ghcr.io/ogirard/lyra-web` holds the homepage and `Lyra.exe`. It serves `/api/info` with version, size and SHA-256.
- `install.ps1` installs to `%LOCALAPPDATA%\Programs\Lyra` without administrator rights. A PowerShell download has no mark of the web, so SmartScreen does not block the first start.
- The app checks `/api/info` at start (4 second limit), shows a quiet banner, and updates only on a click. A helper script replaces the EXE after the app ends and rolls back on an error.
- A Windows runner builds `Lyra.exe`, because the Windows SDK embeds the icon. The image build on Linux copies the EXE.

## Consequences

- There is no code signing. The SHA-256 check protects against a damaged download, not against a changed server.
- The Pi updates with `lyra update`, by hand or at night.
