#!/usr/bin/env bash
# Regenerate apps/backend/openapi/v1.json by booting the API and fetching the
# native /openapi/v1.json endpoint. Run after any controller / DTO change.
#
# Prerequisite: docker compose stack up so the SomaMigrations connection works.
set -euo pipefail

cd "$(dirname "$0")/.."

dotnet build Soma.sln -nologo --configuration Debug

ASPNETCORE_ENVIRONMENT=Development \
  dotnet run --project src/Soma.Api --no-build --no-launch-profile \
  --urls http://localhost:5500 > /tmp/soma-openapi-boot.log 2>&1 &
APP_PID=$!

cleanup() {
  kill "$APP_PID" 2>/dev/null || true
  wait "$APP_PID" 2>/dev/null || true
}
trap cleanup EXIT

for _ in $(seq 1 60); do
  if curl -sfo /dev/null http://localhost:5500/openapi/v1.json; then
    break
  fi
  sleep 1
done

mkdir -p openapi
curl -sf http://localhost:5500/openapi/v1.json > /tmp/openapi-raw.json
python3 -m json.tool /tmp/openapi-raw.json > openapi/v1.json

echo "Wrote openapi/v1.json ($(wc -c < openapi/v1.json) bytes)"
