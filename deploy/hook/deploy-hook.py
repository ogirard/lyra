#!/usr/bin/env python3
"""Deploy hook on the Pi: a release workflow on GitHub starts the host command `<app> update`.

Routes (behind Caddy, which adds TLS):
  POST /hooks/<app>/update   Start `<app> update` in the background. 202, or 409 while it runs.
  GET  /hooks/<app>/status   {state, started, finished, exitCode, log}. state: idle, running, done, failed.

Each request needs the header `Authorization: Bearer <token>`. The token of an app is in
~/.config/deploy-hook/<app>.token (mode 600). The hook reads it at each request, so a new token
needs no restart. A token can only start the fixed command of its own app. The command pulls the
newest signed image from GHCR, so a stolen token can at worst restart the current version.

Setup: docs/server-setup.md in the Lyra repo.
"""

import hmac
import json
import os
import subprocess
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

APPS = {
    "lyra": ["/usr/local/bin/lyra", "update"],
    "blockwerk": ["/usr/local/bin/blockwerk", "update"],
    "husiprofi": ["/usr/local/bin/husiprofi", "update"],
    "speed": ["/usr/local/bin/speed", "update"],
    "kontor": ["/usr/local/bin/kontor", "update"],
    "familiegirard": ["/usr/local/bin/familiegirard", "update"],
    "minecraft": ["/usr/local/bin/minecraft", "update"],
    "biblio": ["/usr/local/bin/biblio", "update"],
    "learn-jazz-piano": ["/usr/local/bin/learn-jazz-piano", "update"],
    "animal-world": ["/usr/local/bin/animal-world", "update"],
    "world-explorer": ["/usr/local/bin/world-explorer", "update"],
    "agenda": ["/usr/local/bin/agenda", "update"],
    "space-explorer": ["/usr/local/bin/space-explorer", "update"],
}
HOME = Path.home()
TOKENS = Path(os.environ.get("DEPLOY_HOOK_TOKENS", HOME / ".config" / "deploy-hook"))
STATE = Path(os.environ.get("DEPLOY_HOOK_STATE", HOME / ".local" / "state" / "deploy-hook"))
PORT = int(os.environ.get("DEPLOY_HOOK_PORT", "9010"))
TIMEOUT = 900
LOG_TAIL = 4000

locks = {app: threading.Lock() for app in APPS}


def now() -> str:
    return time.strftime("%Y-%m-%dT%H:%M:%S%z")


def read_state(app: str) -> dict:
    try:
        return json.loads((STATE / f"{app}.json").read_text())
    except (OSError, ValueError):
        return {"state": "idle"}


def write_state(app: str, state: dict) -> None:
    STATE.mkdir(parents=True, exist_ok=True)
    tmp = STATE / f"{app}.json.tmp"
    tmp.write_text(json.dumps(state))
    tmp.replace(STATE / f"{app}.json")


def run_update(app: str) -> None:
    try:
        run_command(app)
    finally:
        locks[app].release()


def run_command(app: str) -> None:
    started = now()
    write_state(app, {"state": "running", "started": started})
    try:
        result = subprocess.run(
            APPS[app],
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            timeout=TIMEOUT,
            cwd=HOME,
        )
        code, log = result.returncode, result.stdout
    except subprocess.TimeoutExpired as ex:
        code, log = -1, f"{ex.output or ''}\nThe update did not end in {TIMEOUT} seconds."
    except OSError as ex:
        code, log = -1, str(ex)
    (STATE / f"{app}.log").write_text(log)
    write_state(
        app,
        {
            "state": "done" if code == 0 else "failed",
            "started": started,
            "finished": now(),
            "exitCode": code,
            "log": log[-LOG_TAIL:],
        },
    )


def authorized(app: str, header: str | None) -> bool:
    if not header or not header.startswith("Bearer "):
        return False
    try:
        token = (TOKENS / f"{app}.token").read_text().strip()
    except OSError:
        return False
    return len(token) >= 32 and hmac.compare_digest(header[7:].strip(), token)


class Handler(BaseHTTPRequestHandler):
    server_version = "deploy-hook"
    sys_version = ""

    def route(self) -> tuple[str, str] | None:
        parts = self.path.split("?")[0].strip("/").split("/")
        if len(parts) == 3 and parts[0] == "hooks" and parts[1] in APPS:
            return parts[1], parts[2]
        return None

    def answer(self, code: int, body: dict) -> None:
        data = json.dumps(body).encode()
        self.send_response(code)
        self.send_header("Content-Type", "application/json")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def handle_route(self, method: str) -> None:
        route = self.route()
        if route is None:
            self.answer(404, {"error": "not_found"})
            return
        app, action = route
        if not authorized(app, self.headers.get("Authorization")):
            self.answer(401, {"error": "unauthorized"})
            return
        if method == "POST" and action == "update":
            if not locks[app].acquire(blocking=False):
                self.answer(409, {"error": "update_running"})
                return
            threading.Thread(target=run_update, args=(app,), daemon=True).start()
            self.answer(202, {"state": "running"})
        elif method == "GET" and action == "status":
            self.answer(200, read_state(app))
        else:
            self.answer(405, {"error": "method_not_allowed"})

    def do_POST(self) -> None:  # noqa: N802
        self.handle_route("POST")

    def do_GET(self) -> None:  # noqa: N802
        self.handle_route("GET")

    def log_message(self, format: str, *args) -> None:  # noqa: A002
        # The journal gets the request line and the status, never a header.
        print(f"{self.address_string()} {format % args}", flush=True)


if __name__ == "__main__":
    ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
