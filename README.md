# Lyra

Lyra shows song texts on a projector during a church service.
One volunteer finds a song by number or text and moves through it while the congregation sings.

This repo is a full rebuild of the old WinForms app with .NET 11 and Avalonia.
State: version 0.1.0, ready for a pilot. Site: https://lyra.familiegirard.ch

![Lyra in the live zone](docs/screenshots/live-en-light.png)

## Commands

```
dotnet build
dotnet test
dotnet run --project src/Lyra.App
dotnet run --project src/Lyra.Tools -- screenshot
```

The legacy import: `Lyra.exe import-legacy <folder> [--replace|--merge] [--dry-run]`.

- [Vision](docs/vision.md)
- [Architecture](docs/architecture.md)
- [Design direction](docs/design.md)
- [Plan](docs/plan.md)
- [Legacy analysis](docs/legacy-analysis.md)
- [Release](docs/release.md) and [server setup](docs/server-setup.md)
- [Layers proposal](docs/layers.md)
- [Decisions](docs/adr/README.md)
- [Log](docs/log.md)
