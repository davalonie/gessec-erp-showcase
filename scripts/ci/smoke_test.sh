#!/usr/bin/env bash
set -euo pipefail

api_url="${SMOKE_API_URL:-http://localhost:8080}"
reports_url="${SMOKE_REPORTS_URL:-http://localhost:8090}"
timeout_seconds="${SMOKE_TIMEOUT_SECONDS:-120}"
deadline=$((SECONDS + timeout_seconds))

until curl --fail --silent "${api_url}/actuator/health/readiness" >/dev/null; do
  if (( SECONDS >= deadline )); then
    echo "Backend no alcanzó readiness en ${timeout_seconds}s" >&2
    exit 1
  fi
  sleep 2
done

curl --fail --silent "${api_url}/actuator/health" | grep -q '"status":"UP"'
curl --fail --silent "${reports_url}/health" | grep -q '"ok":true'

if [[ -n "${SMOKE_REPORTS_TOKEN:-}" ]]; then
  curl --fail --silent -X POST \
    -H "Authorization: Bearer ${SMOKE_REPORTS_TOKEN}" \
    "${reports_url}/informes/semanal?semana=anterior" | grep -q '"ok":true'
fi

if [[ -n "${SMOKE_USER:-}" && -n "${SMOKE_PASSWORD:-}" ]]; then
  token="$(curl --fail --silent -H 'Content-Type: application/json' \
    -d "{\"username\":\"${SMOKE_USER}\",\"password\":\"${SMOKE_PASSWORD}\"}" \
    "${api_url}/api/v1/auth/login" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')"
  test -n "${token}"
  curl --fail --silent -H "Authorization: Bearer ${token}" \
    "${api_url}/api/v1/incidencias/listado?page=0&size=1" >/dev/null
fi

echo "Smoke test correcto"
