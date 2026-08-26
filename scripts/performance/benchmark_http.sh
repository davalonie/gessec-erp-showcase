#!/usr/bin/env bash
set -euo pipefail

base_url="${BENCH_BASE_URL:-https://api.gessec.netsistemas.com/api/v1}"
samples="${BENCH_SAMPLES:-20}"
concurrency="${BENCH_CONCURRENCY:-1}"
delay_ms="${BENCH_DELAY_MS:-100}"
timeout_seconds="${BENCH_TIMEOUT_SECONDS:-15}"

: "${BENCH_USERNAME:?Define BENCH_USERNAME con una cuenta de pruebas de solo lectura}"
: "${BENCH_PASSWORD:?Define BENCH_PASSWORD; no la escribas en el script}"
[[ "$samples" =~ ^[1-9][0-9]*$ ]] || { echo "BENCH_SAMPLES debe ser un entero positivo" >&2; exit 2; }
[[ "$concurrency" =~ ^[1-9][0-9]*$ ]] || { echo "BENCH_CONCURRENCY debe ser un entero positivo" >&2; exit 2; }
[[ "$delay_ms" =~ ^[0-9]+$ ]] || { echo "BENCH_DELAY_MS debe ser un entero no negativo" >&2; exit 2; }
case "$base_url" in
  https://*) ;;
  *) echo "BENCH_BASE_URL debe usar HTTPS" >&2; exit 2 ;;
esac
base_url="${base_url%/}"

for command in awk curl jq mktemp sort; do
  command -v "$command" >/dev/null || { echo "Falta el comando requerido: $command" >&2; exit 2; }
done

tmp_dir="$(mktemp -d)"
trap 'rm -rf "$tmp_dir"' EXIT
results="$tmp_dir/resultados.tsv"

login_body="$(jq -n --arg username "$BENCH_USERNAME" --arg password "$BENCH_PASSWORD" \
  '{username: $username, password: $password}')"
login_response="$(curl --fail-with-body --silent --show-error \
  --connect-timeout 5 --max-time "$timeout_seconds" \
  -H 'Content-Type: application/json' \
  --data "$login_body" "$base_url/auth/login")"
token="$(jq -er '.token | select(type == "string" and length > 0)' <<<"$login_response")"
unset login_body login_response BENCH_PASSWORD

endpoints=(
  "centro_operativo|centro-operativo"
  "activaciones|alarmas_activas/listado?page=0&size=20"
  "incidencias|incidencias/listado?page=0&size=20"
  "patrullas|patrullas/listado?page=0&size=20"
  "alarmas|alarmas/listado?page=0&size=20"
  "residentes|residentes/listado?page=0&size=20"
  "vehiculos|vehiculos/listado?page=0&size=20"
  "empleados|empleados/listado?page=0&size=20"
  "urbanizaciones|urbanizaciones/listado?page=0&size=20"
)

request() {
  local name="$1" path="$2" measurement
  if measurement="$(curl --silent --show-error --output /dev/null \
      --connect-timeout 5 --max-time "$timeout_seconds" \
      -H "Authorization: Bearer $token" \
      --write-out $'%{time_starttransfer}\t%{time_total}\t%{size_download}\t%{http_code}' \
      "$base_url/$path")"; then
    printf '%s\t%s\n' "$name" "$measurement" >>"$results"
  else
    printf '%s\t0\t0\t0\t000\n' "$name" >>"$results"
  fi
}

echo "Calentando ${#endpoints[@]} endpoints..."
for definition in "${endpoints[@]}"; do
  IFS='|' read -r name path <<<"$definition"
  request "$name" "$path"
done
: >"$results"

echo "Midiendo $samples muestras por endpoint con concurrencia $concurrency..."
delay_seconds="$(awk -v ms="$delay_ms" 'BEGIN { printf "%.3f", ms / 1000 }')"
for definition in "${endpoints[@]}"; do
  IFS='|' read -r name path <<<"$definition"
  running=0
  for ((sample = 1; sample <= samples; sample++)); do
    request "$name" "$path" &
    ((running += 1))
    if ((running >= concurrency)); then
      wait
      running=0
      if ((delay_ms > 0)); then
        sleep "$delay_seconds"
      fi
    fi
  done
  wait
done

percentiles() {
  local name="$1" column="$2"
  awk -F '\t' -v name="$name" -v column="$column" '$1 == name && $5 == "200" { print $column * 1000 }' "$results" \
    | sort -n \
    | awk '
      { values[NR] = $1; sum += $1 }
      END {
        if (NR == 0) { print "-\t-\t-\t-"; exit }
        p50 = int((NR * 0.50) + 0.999999)
        p95 = int((NR * 0.95) + 0.999999)
        p99 = int((NR * 0.99) + 0.999999)
        printf "%.1f\t%.1f\t%.1f\t%.1f", sum / NR, values[p50], values[p95], values[p99]
      }'
}

printf '\n%-22s %7s %9s %9s %9s %9s %9s %9s\n' \
  "endpoint" "ok/total" "media" "p50" "p95" "p99" "TTFB p95" "media KiB"
for definition in "${endpoints[@]}"; do
  IFS='|' read -r name _ <<<"$definition"
  total="$(awk -F '\t' -v name="$name" '$1 == name { count++ } END { print count + 0 }' "$results")"
  ok="$(awk -F '\t' -v name="$name" '$1 == name && $5 == "200" { count++ } END { print count + 0 }' "$results")"
  IFS=$'\t' read -r average p50 p95 p99 <<<"$(percentiles "$name" 3)"
  IFS=$'\t' read -r _ _ ttfb_p95 _ <<<"$(percentiles "$name" 2)"
  average_kib="$(awk -F '\t' -v name="$name" \
    '$1 == name && $5 == "200" { bytes += $4; count++ } END { if (count) printf "%.1f", bytes / count / 1024; else print "-" }' \
    "$results")"
  printf '%-22s %3s/%-3s %7s ms %7s ms %7s ms %7s ms %7s ms %7s KiB\n' \
    "$name" "$ok" "$total" "$average" "$p50" "$p95" "$p99" "$ttfb_p95" "$average_kib"
done

errors="$(awk -F '\t' '$5 != "200" { count++ } END { print count + 0 }' "$results")"
if ((errors > 0)); then
  echo "El benchmark registró $errors respuestas fallidas:" >&2
  awk -F '\t' '$5 != "200" { codes[$5]++ } END { for (code in codes) print "  HTTP " code ": " codes[code] }' "$results" >&2
  exit 1
fi
