# 0001 – Avalonia for the UI

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

Lyra needs one EXE for Windows 11 with two windows: the control window and a borderless projector window. The owner wants .NET 11 and C#. Cross-platform is welcome but not necessary. Headless screenshots must be possible for docs and tests.

## Options

1. WinForms, like the old app. Simple, but dated look and weak support for a calm, modern design and for dark mode.
2. WPF. Mature on Windows, but no headless renderer, and Windows only.
3. WinUI 3. Modern look, but packaging is heavy and a single self-contained EXE is hard.
4. Avalonia 12 with the Fluent theme.

## Decision

Option 4. Avalonia gives a single-file EXE, light and dark theme variants that follow Windows, compiled bindings, and `Avalonia.Headless` for tests and screenshots.

## Consequences

- The tests drive the real main window headless (`tests/Lyra.App.Tests`).
- `Lyra.Tools screenshot` renders all screens for the docs and the homepage.
- The EXE is about 50 MB, because it holds the .NET runtime and Skia.
