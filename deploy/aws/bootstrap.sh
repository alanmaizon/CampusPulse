#!/usr/bin/env bash
set -euo pipefail

: "${CAMPUSPULSE_COMMIT:?}"
: "${CAMPUSPULSE_DOMAIN:?}"
: "${CAMPUSPULSE_AUTHORITY:?}"
: "${CAMPUSPULSE_AUDIENCE:?}"
: "${CAMPUSPULSE_REQUIRED_SCOPE:?}"

apt-get update
DEBIAN_FRONTEND=noninteractive apt-get install -y docker.io docker-compose-v2 git python3
systemctl enable --now docker

git clone --no-checkout https://github.com/alanmaizon/CampusPulse.git /opt/campuspulse
git -C /opt/campuspulse fetch --depth 1 origin "$CAMPUSPULSE_COMMIT"
git -C /opt/campuspulse checkout --detach FETCH_HEAD

python3 - <<'PY'
import os
import re
import secrets
from pathlib import Path

domain = os.environ["CAMPUSPULSE_DOMAIN"]
authority = os.environ["CAMPUSPULSE_AUTHORITY"]
audience = os.environ["CAMPUSPULSE_AUDIENCE"]
scope = os.environ["CAMPUSPULSE_REQUIRED_SCOPE"]
commit = os.environ["CAMPUSPULSE_COMMIT"]

if not re.fullmatch(r"[a-z0-9.-]+", domain):
    raise ValueError("CAMPUSPULSE_DOMAIN must be a DNS hostname.")
if not authority.startswith("https://") or not audience or not scope:
    raise ValueError("Cognito issuer, audience, and scope must be configured.")

values = {
    "POSTGRES_PASSWORD": secrets.token_urlsafe(48),
    "CAMPUSPULSE_IMAGE_TAG": commit[:12],
    "CAMPUSPULSE_DOMAIN": domain,
    "CAMPUSPULSE_AUTHORITY": authority,
    "CAMPUSPULSE_AUDIENCE": audience,
    "CAMPUSPULSE_REQUIRED_SCOPE": scope,
}
path = Path("/opt/campuspulse/.env")
descriptor = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600)
with os.fdopen(descriptor, "w", encoding="utf-8") as environment:
    for key, value in values.items():
        environment.write(f"{key}={value}\n")
PY

cd /opt/campuspulse
compose=(docker compose --env-file .env -f deploy/aws/compose.yaml --project-directory /opt/campuspulse)
"${compose[@]}" up -d postgres
"${compose[@]}" --profile migrate run --rm migrate
"${compose[@]}" up -d --build api caddy
