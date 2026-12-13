# Release

This runbook makes a new version of Lyra. A release builds `Lyra.exe`, attaches it to the GitHub release, and pushes the image `ghcr.io/ogirard/lyra-web`. The Pi then serves the new version, and each Lyra checks it at its next start.

## Before the release

1. Make sure that `main` is green in CI.
2. Set the new version in `VERSION`. Use semantic versions: a patch release never changes the data format.
3. Add the notes for the version to `release-notes.json`, in German and in English. The app shows them in the update banner.
4. If the version changes the data format, make sure that a migration step and its test exist (architecture, section 4.1).
5. Render new screenshots when the UI changed:

   ```
   dotnet run --project src/Lyra.Tools -- screenshot
   ```

6. Add an entry to `docs/log.md`. Commit and push to `main`.

## Make the release

1. Check the release:

   ```
   dotnet run --project src/Lyra.Tools -- release --dry-run
   ```

2. Make the release:

   ```
   dotnet run --project src/Lyra.Tools -- release
   ```

   The command makes the GitHub release `vX.Y.Z` on `main`. It stops when the work tree has changes, when `main` and `origin/main` differ, when the tag exists, or when the notes are missing.

3. Watch the workflow **Release** on GitHub (about 10 minutes):

   ```
   gh run watch
   ```

4. The last step of the workflow, **Update the Pi**, calls the deploy hook on the Pi. It waits for `lyra update` and fails when `https://lyra.familiegirard.ch/api/info` does not show the new version.
5. When that step fails, read its log on GitHub. Then update by hand:

   ```
   ssh rasparis lyra update
   ```

## Test image

A manual run of the workflow **Release** on `main` makes the image tag `edge`. It does not change `latest`, so the Pi keeps the released version.

## When the release fails

- The workflow stops before it pushes anything when the tag and `VERSION` differ. Delete the release and the tag, fix `VERSION`, and make the release again.
- When the image push fails, run the failed job again on GitHub.
