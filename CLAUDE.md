# Lyra

Lyra shows song texts on a projector during a church service. One EXE for Windows 11, data in one local folder.
This repo is a full rebuild. The old app is in `X:\home\lyra-legacy` (read-only reference).

## Read first

1. `docs/vision.md`: goals, guardrails, terms
2. `docs/architecture.md`: stack, data, presentation, update, crash handling
3. `docs/design.md`: look and layout
4. `docs/plan.md`: milestones and open questions
5. `docs/legacy-analysis.md`: how the old app works
6. `docs/log.md`: what changed, newest first

## Guardrails

- The real song data (`X:\home\lyra-legacy\current-data`) never goes into this repo, an image, a screenshot or a test fixture. Song texts have copyright. Samples in `samples/` are public domain only.
- Do not change `X:\home\lyra-legacy`.
- Nothing interrupts a running presentation. The projector shows no UI.
- A patch release never changes the data format. A format change needs a migration step and a test.
- Ask before a push, a release, or a change on the Pi.

## Language and terms

- All repo content is English: code, comments, docs, commits. German is a UI translation only.
- German UI text uses Swiss spelling (no ß) and the Du-form.
- Use the terms of `docs/vision.md`. One name for one thing: anchor, aside, theme, list, presentation, live zone.
- Prose follows Simplified Technical English: active voice, short sentences, no contractions.

## Stack

.NET 11, C#, Avalonia, CommunityToolkit.Mvvm, System.Text.Json, xUnit, Avalonia.Headless, CSharpier.
Web: ASP.NET Core minimal API in a container on the owner's Raspberry Pi (`ghcr.io/ogirard/lyra-web`).
The sibling project `X:\home\blockwerk` is the pattern for release, update and web. Read its `docs/specs/deployment.md` before a change in that area.

## Commands

The `justfile` holds the dev recipes (`just` lists them). The app recipes use the sandbox `.sandbox/`. Keep this list and the justfile current:

```
dotnet build
dotnet test
dotnet csharpier check .
dotnet run --project src/Lyra.App
dotnet run --project src/Lyra.Tools -- tokens
dotnet run --project src/Lyra.Tools -- screenshot
dotnet run --project src/Lyra.Tools -- icon
dotnet run --project src/Lyra.Tools -- release --dry-run
```

The screenshot command needs the folder `C:\Users\Public\Documents\Lyra Demo` to be absent. Tests and screenshots set `LYRA_HOME`, so they never touch the real app home.

## Code conventions

- `Lyra.Core` has no UI dependency. Rules that a test can check live there.
- Nullable on, warnings are errors, file-scoped namespaces, one public type for each file.
- UI strings come from `lang/de.json` and `lang/en.json`. No literal UI text in code or markup.
- The help texts are in `src/Lyra.App/Help/de.md` and `en.md` (format: `HelpDocument` in `Lyra.Core`). Both files have the same topic ids. A new feature gets a help paragraph.
- Colours, type and spacing come from `design/tokens.json`. No literal colour in code or markup.
- JSON fields are camelCase.

## Versions and release

- `VERSION` is the one source of the version.
- Tags `vX.Y.Z` on `main` only.
- Commit message: one English sentence in the imperative, no prefix (`Add the legacy import`).
- Branches: `feature/<area>-<name>`, `fix/<name>`.

## Definition of done

1. Tests pass, and the build has no warning.
2. The format check passes.
3. A UI change has a screenshot in light and dark mode.
4. An architecture decision has an ADR in `docs/adr/`.
5. The docs match the code.
6. `docs/log.md` has an entry.
