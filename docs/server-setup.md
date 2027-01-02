# Server setup

This runbook sets up the Lyra web site on the Raspberry Pi `rasparis` (arm64, Docker, Caddy). The site serves the homepage, `/api/info`, `/download/Lyra.exe` and `/install.ps1`. It has no data and no login.

## State on 2026-12-13

- DNS: `lyra.familiegirard.ch` is a CNAME to `fam-girard-fuchur.asuscomm.com`.
- Caddy: the block `lyra.familiegirard.ch` in `/etc/caddy/Caddyfile` sends requests to `localhost:8090`. It shows a placeholder page when the container does not run.
- The folder `~/lyra` holds `docker-compose.yml`. The command `/usr/local/bin/lyra` and the timer `lyra-update.timer` are installed.
- The deploy hook `deploy-hook.service` runs (replaced on 2027-01-02, see [Deploy hook](#deploy-hook)). Caddy sends `/hooks/*` of the Lyra and the Blockwerk site to it.

## First setup

1. Copy the files from the repo to the Pi:

   ```
   scp deploy/docker-compose.yml rasparis:~/lyra/docker-compose.yml
   scp deploy/lyra deploy/lyra-update.service deploy/lyra-update.timer rasparis:/tmp/
   ```

2. Install the command and the timer:

   ```
   ssh rasparis 'sudo install -m 755 /tmp/lyra /usr/local/bin/lyra && sudo install -m 644 /tmp/lyra-update.service /tmp/lyra-update.timer /etc/systemd/system/ && sudo systemctl daemon-reload && sudo systemctl enable --now lyra-update.timer'
   ```

3. Make sure that Docker on the Pi can read `ghcr.io/ogirard/lyra-web`. The package is private, like the repo. The login of Blockwerk in `~/.docker/config.json` works when its token has the scope `read:packages`. Else log in once:

   ```
   ssh rasparis 'docker login ghcr.io -u ogirard'
   ```

4. Start the site:

   ```
   ssh rasparis lyra update
   ```

5. Make sure that the site answers:

   ```
   curl -s https://lyra.familiegirard.ch/api/info
   ```

## Deploy hook

> **Replaced on 2027-01-02.** The agent of the App Platform (`app-platform-agent.service`) now serves the same addresses on the same port. It uses the same tokens, so the release workflow of Lyra is unchanged.
>
> Do not install or start `deploy-hook.service`. Both services use port 9010. The steps for the tokens and for Caddy below are still valid. The rest of this section describes the old service.

The release workflows of Lyra and Blockwerk update the Pi through a small service ([ADR 0006](adr/0006-a-release-updates-the-pi-through-a-deploy-hook.md)).

| Item | Place |
|---|---|
| Source | `deploy/hook/deploy-hook.py`, installed to `/usr/local/lib/deploy-hook/` |
| Service | `deploy-hook.service`, user `ogirard`, `127.0.0.1:9010` |
| Tokens | `~/.config/deploy-hook/lyra.token` and `blockwerk.token` (mode 600), and the secret `DEPLOY_HOOK_TOKEN` in each repo |
| Last run | `~/.local/state/deploy-hook/<app>.json` and `<app>.log` |
| Service log | `journalctl -u deploy-hook` |

Install or update the hook:

1. Copy the files:

   ```
   scp deploy/hook/deploy-hook.py deploy/hook/deploy-hook.service rasparis:/tmp/
   ```

2. Install and start the service:

   ```
   ssh rasparis 'sudo install -D -m 755 /tmp/deploy-hook.py /usr/local/lib/deploy-hook/deploy-hook.py && sudo install -m 644 /tmp/deploy-hook.service /etc/systemd/system/ && sudo systemctl daemon-reload && sudo systemctl enable --now deploy-hook && sudo systemctl restart deploy-hook'
   ```

Make a new token for an app (here `lyra`). The commands never show the token:

```
tok=$(openssl rand -hex 32)
printf %s "$tok" | ssh rasparis 'umask 077; mkdir -p ~/.config/deploy-hook; cat > ~/.config/deploy-hook/lyra.token'
printf %s "$tok" | gh secret set DEPLOY_HOOK_TOKEN -R ogirard/lyra
unset tok
```

## Caddy block

```
lyra.familiegirard.ch {
    handle /hooks/* {
        reverse_proxy localhost:9010
    }
    handle {
        reverse_proxy localhost:8090
    }
    handle_errors {
        header Content-Type "text/html; charset=utf-8"
        respond "<!doctype html>…Lyra · Bald hier. · Coming soon…" 503
    }
}
```

After a change: `sudo caddy validate --config /etc/caddy/Caddyfile`, then `sudo systemctl reload caddy`. Caddy 2.6 does not accept status codes after `handle_errors`.

## Daily use

| Command | Effect |
|---|---|
| `lyra update` | Pull the newest image. Restart when it changed. |
| `lyra status` | Show the container and the version. |
| `lyra logs` | Follow the log. |
| `lyra restart` | Restart the container. |
| `systemctl list-timers lyra-update.timer` | Show the next nightly update. |
