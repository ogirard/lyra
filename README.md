# Lyra

Lyra shows song texts on a projector during a church service.
One volunteer finds a song by number or text and moves through it while the congregation sings.

This repo is a full rebuild of the old WinForms app with .NET 11 and Avalonia.
State: version 0.1.0, ready for a pilot. Site: https://lyra.familiegirard.ch

![Lyra in the live zone](docs/screenshots/live-en-light.png)

## Commands

Run `just` for the list of dev recipes. The app recipes use the sandbox `.sandbox/`, not `%LOCALAPPDATA%\Lyra`.

```
just check            format check, build and test
just run              start the app with the sample songs
just import           import the old data into the sandbox
just update-server    update test, terminal 1
just update-client    update test, terminal 2
```

The legacy import: `Lyra.exe import-legacy <folder> [--replace|--merge] [--dry-run]`.

- [Vision](docs/vision.md)
- [Architecture](docs/architecture.md)
- [Design direction](docs/design.md)
- [Plan](docs/plan.md)
- [Legacy analysis](docs/legacy-analysis.md)
- [Release](docs/release.md) and [server setup](docs/server-setup.md)
- [Slides and pictures](docs/specs/slides-and-pictures.md)
- [Decisions](docs/adr/README.md)
- [Log](docs/log.md)

## License

The code is under the [MIT license](LICENSE). The sample songs in `samples/` are in the public domain. Song data of a church is not part of this repo.
