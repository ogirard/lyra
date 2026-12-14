# 0011 – Phone remote in the local network

Status: accepted
Date: 2026-12-14
Deciders: owner, Claude

## Context

The owner wants to control the presentation from a phone, with the same controls as the live zone. The remote must only work while Lyra runs on the PC. The phone must not need an app.

## Decision

- Lyra holds a small web server (Kestrel from ASP.NET Core, `FrameworkReference Microsoft.AspNetCore.App`). It runs inside the app and stops with the app. A setting switches it on. It is off by default.
- The server gives one page (`Remote/remote.html`, with `tokens.css` of the homepage) and one WebSocket (`/ws`). The page needs no build step and no framework.
- The phone sends the secret key as its first message. A wrong key closes the socket with code 1008, after a wait of one second. The key has 128 random bits and lives in the settings of the PC, not in the data folder. "New key" disconnects each phone.
- The QR code holds `http://<address>:<port>/#k=<key>`. The key is in the fragment, so no request sends it in the address. The page keeps the key in the local storage of the phone and removes it from the address bar.
- Lyra sends the full state as JSON after each change, and a PNG preview (640 × 360) at most every 120 ms. One loop for each phone sends the messages in order. A slow phone skips pictures.
- A command from the phone is a JSON object with a name from a fixed list (`RemoteCommand`). The app does it like a click in the live zone, on the UI thread.
- The default port is 5170. `LYRA_REMOTE_ADDRESS=127.0.0.1` keeps a dev run off the network.

## Alternatives

- `HttpListener`: needs a URL reservation with admin rights for an address other than localhost.
- A Cloudflare quick tunnel: works also when the Wi-Fi keeps the devices apart, but puts the page on the internet and needs `cloudflared.exe`. The owner tests the local network first. The tunnel can come later as an option.
- A relay on the Pi: needs no extra program, but is a change on the Pi.

## Consequences

- Lyra.exe is about 15 MB larger (about 65 MB).
- Windows asks one time to let Lyra through the firewall. The user allows private networks only.
- The traffic is plain HTTP in the local network. The key protects the control, not the content.
- A guest Wi-Fi that keeps the devices apart blocks the remote.
- A remote error never stops the presentation: a failed preview writes to the log only.
