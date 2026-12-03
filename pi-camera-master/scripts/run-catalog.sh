#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -f .env ]]; then set -a; source ./.env; set +a; fi
mkdir -p demo-media
media="$PWD/demo-media"
cd pi-camera
exec dotnet run -c Release -- --catalog-only --out="$media" --api-url=http://127.0.0.1:5000
