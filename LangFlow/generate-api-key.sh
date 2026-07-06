#!/usr/bin/env sh
# ---------------------------------------------------------------------------
# Mint a LangFlow API key for the backend.
#
# A fresh LangFlow instance has no API keys, and /api/v1/run requires one (even
# with AUTO_LOGIN). This runs AFTER langflow is healthy: it uses the auto-login
# session to create an API key and writes the value to a shared volume file that
# the backend reads at startup (LangFlow__ApiKey).
#
# Idempotent enough: re-running just mints another valid key and overwrites the
# file. The key is encrypted at rest by LangFlow using LANGFLOW_SECRET_KEY, so
# that must be a stable, valid Fernet key for the key to survive restarts.
# ---------------------------------------------------------------------------
set -eu

LANGFLOW_URL="${LANGFLOW_URL:-http://langflow:7860}"
OUT_FILE="${OUT_FILE:-/shared/langflow_api_key}"

LANGFLOW_URL="$LANGFLOW_URL" OUT_FILE="$OUT_FILE" python3 - <<'PY'
import json, os, sys, time, urllib.request, urllib.error

base = os.environ["LANGFLOW_URL"].rstrip("/")
out_file = os.environ["OUT_FILE"]

def call(method, path, token=None, body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(base + path, data=data, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    with urllib.request.urlopen(req, timeout=30) as resp:
        return resp.status, resp.read().decode()

# Wait for langflow to accept auto-login (belt-and-suspenders vs. healthcheck).
token = None
for attempt in range(30):
    try:
        status, body = call("GET", "/api/v1/auto_login")
        if status == 200:
            token = json.loads(body).get("access_token")
            if token:
                break
    except (urllib.error.URLError, urllib.error.HTTPError, ConnectionError) as exc:
        print(f"[keygen] waiting for langflow ({attempt}): {exc}")
    time.sleep(3)

if not token:
    print("[keygen] ERROR: could not obtain auto-login token from LangFlow", file=sys.stderr)
    sys.exit(1)

status, body = call("POST", "/api/v1/api_key/", token=token, body={"name": "finsight-backend"})
if status != 200:
    print(f"[keygen] ERROR creating API key: HTTP {status}: {body[:200]}", file=sys.stderr)
    sys.exit(1)

api_key = json.loads(body)["api_key"]
os.makedirs(os.path.dirname(out_file), exist_ok=True)
with open(out_file, "w", encoding="utf-8") as f:
    f.write(api_key)
print(f"[keygen] wrote LangFlow API key ({api_key[:8]}...) to {out_file}")
PY

echo "[keygen] done."
