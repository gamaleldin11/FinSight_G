#!/usr/bin/env sh
# ---------------------------------------------------------------------------
# FinSight LangFlow flow preparation (runs in the `langflow-init` container
# BEFORE the langflow service boots and reads LANGFLOW_LOAD_FLOWS_PATH).
#
# Takes the pristine, secret-free flow exports from ./flows (mounted read-only
# at /flows-src) and writes deploy-ready copies to the shared runtime volume
# (/flows-runtime), patching three things from environment variables:
#
#   1. LLM key   — every `api_key` field stored via load_from_db (ITIGatewayModel
#                  + ToolCallingAgent) is set to $ITI_GATEWAY_API_KEY inline.
#   2. Backend   — the flows' tool/webhook base URL https://localhost:7124 is
#                  repointed to $BACKEND_BASE_URL (the compose service).
#   3. Webhook   — the shared secret literal is (re)set to $WEBHOOK_SECRET so it
#                  stays in sync with the backend's LangFlow__WebhookSecret.
#
# Secrets come only from the environment (.env) — never committed to the repo.
# ---------------------------------------------------------------------------
set -eu

SRC_DIR="${FLOWS_SRC_DIR:-/flows-src}"
OUT_DIR="${FLOWS_OUT_DIR:-/flows-runtime}"
BACKEND_BASE_URL="${BACKEND_BASE_URL:-http://backend:8080}"
OLD_BACKEND_URL="${OLD_BACKEND_URL:-https://localhost:7124}"

if [ -z "${ITI_GATEWAY_API_KEY:-}" ]; then
  echo "[inject-secrets] ERROR: ITI_GATEWAY_API_KEY is not set. AI flows would fail." >&2
  exit 1
fi
: "${WEBHOOK_SECRET:?[inject-secrets] ERROR: WEBHOOK_SECRET is not set}"

mkdir -p "$OUT_DIR"

ITI_GATEWAY_API_KEY="$ITI_GATEWAY_API_KEY" \
WEBHOOK_SECRET="$WEBHOOK_SECRET" \
BACKEND_BASE_URL="$BACKEND_BASE_URL" \
OLD_BACKEND_URL="$OLD_BACKEND_URL" \
SRC_DIR="$SRC_DIR" OUT_DIR="$OUT_DIR" \
python3 - <<'PY'
import json, os, glob, sys

src_dir = os.environ["SRC_DIR"]
out_dir = os.environ["OUT_DIR"]
iti_key = os.environ["ITI_GATEWAY_API_KEY"]
webhook_secret = os.environ["WEBHOOK_SECRET"]
backend_url = os.environ["BACKEND_BASE_URL"]
old_url = os.environ["OLD_BACKEND_URL"]

# The committed flows carry this placeholder instead of a real secret; it is
# replaced with the deployment's WEBHOOK_SECRET so the flow stays in sync with
# the backend. (Never hard-code the real secret here — it would land in git.)
SECRET_PLACEHOLDERS = ("__WEBHOOK_SECRET__",)

files = sorted(glob.glob(os.path.join(src_dir, "*.json")))
if not files:
    print(f"[inject-secrets] ERROR: no flow JSON files in {src_dir}", file=sys.stderr)
    sys.exit(1)

for path in files:
    with open(path, "r", encoding="utf-8") as f:
        flow = json.load(f)

    api_key_fields = 0
    code_fields_fixed = 0
    for node in flow.get("data", {}).get("nodes", []):
        tmpl = node.get("data", {}).get("node", {}).get("template", {})
        for field, spec in tmpl.items():
            if not isinstance(spec, dict):
                continue
            # Bake the LLM key inline for any credential pulled from the DB.
            if field == "api_key" and spec.get("load_from_db"):
                spec["value"] = iti_key
                spec["load_from_db"] = False
                api_key_fields += 1
            # Custom-component `code` is exported here as a LIST of source lines;
            # LangFlow's loader calls compile() on it and fails ("arg 1 must be a
            # string"), then can't register the component (ITIGatewayModel). Join
            # the lines back into a single source string so it compiles + registers.
            if field == "code" and isinstance(spec.get("value"), list):
                # `code` is exported as a LIST of source lines, but inconsistently:
                # some elements keep a trailing CR, others have NO separator at all
                # (so a naive join merges "Generator"+"from"). Strip each element's
                # trailing CR/LF and rejoin with LF to reconstruct valid Python.
                spec["value"] = "\n".join(
                    line.rstrip("\r\n") if isinstance(line, str) else str(line)
                    for line in spec["value"]
                )
                code_fields_fixed += 1

    # String-level replacements for embedded tool/webhook URLs + shared secret.
    blob = json.dumps(flow)
    blob = blob.replace(old_url, backend_url)
    for placeholder in SECRET_PLACEHOLDERS:
        blob = blob.replace(placeholder, webhook_secret)
    flow = json.loads(blob)

    out_path = os.path.join(out_dir, os.path.basename(path))
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(flow, f, ensure_ascii=False)

    print(f"[inject-secrets] {os.path.basename(path)}: "
          f"api_key fields patched={api_key_fields}, code fields normalized={code_fields_fixed}, "
          f"backend->{backend_url}")

print(f"[inject-secrets] wrote {len(files)} flow(s) to {out_dir}")
PY

echo "[inject-secrets] done."
