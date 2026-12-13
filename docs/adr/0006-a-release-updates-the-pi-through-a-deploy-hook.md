# 0006 – A release updates the Pi through a deploy hook

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

After a release, the Pi got the new image only with `lyra update` by hand or with the nightly timer. The owner wants the release workflow to update the Pi and to show a failure. An API key is enough protection. Blockwerk on the same Pi needs the same.

## Options

1. A deploy hook on the host: a small HTTP service behind Caddy, a bearer token for each app, a fixed command for each app.
2. A token route inside `Lyra.Web`. The container cannot pull and recreate itself without the Docker socket.
3. A GitHub self-hosted runner on the Pi. It runs any workflow code on the host.
4. SSH from GitHub with a key restricted to one command. It needs the SSH port open to the internet.

## Decision

Option 1. `deploy/hook/deploy-hook.py` runs as `deploy-hook.service` on `127.0.0.1:9010`. Caddy sends `/hooks/*` of `lyra.familiegirard.ch` and `blockwerk.familiegirard.ch` to it.

- `POST /hooks/<app>/update` starts `<app> update` in the background (202, or 409 while it runs). `GET /hooks/<app>/status` gives the state and the log.
- The token of an app is in `~/.config/deploy-hook/<app>.token` on the Pi and in the repo secret `DEPLOY_HOOK_TOKEN`. The comparison takes constant time.
- The step **Update the Pi** of `release.yml` runs for a published release only. It waits for the end of the update and checks the version in `/api/info`.

## Consequences

- A stolen token can at worst run `lyra update` again, which pulls the current signed image from GHCR.
- The nightly timer stays as a fallback.
- The hook is Python 3 from Debian, with no extra package.
