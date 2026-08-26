#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 || ! "$1" =~ ^[0-9]+\.[0-9]+\.[0-9]+([.-][0-9A-Za-z.-]+)?$ ]]; then
  echo "Uso: $0 VERSION (por ejemplo 1.2.0)" >&2
  exit 2
fi

version="$1"
root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
branch="$(git -C "$root_dir" branch --show-current)"

for command in docker dotnet git trivy; do
  command -v "$command" >/dev/null || { echo "Falta el comando $command" >&2; exit 1; }
done
[[ -n "$branch" ]] || { echo "No se permiten releases desde detached HEAD" >&2; exit 1; }
git -C "$root_dir" diff --quiet && git -C "$root_dir" diff --cached --quiet || {
  echo "El worktree debe estar limpio; crea y revisa el commit antes del release" >&2; exit 1;
}

git -C "$root_dir" fetch --quiet origin "$branch" --tags
[[ "$(git -C "$root_dir" rev-list --count "HEAD..origin/$branch")" == 0 ]] || {
  echo "La rama local está por detrás de origin/$branch" >&2; exit 1;
}
! git -C "$root_dir" rev-parse --verify --quiet "refs/tags/v$version" >/dev/null || {
  echo "Ya existe el tag v$version" >&2; exit 1;
}

# El Dockerfile del backend compila con JDK 21 y ejecuta Maven, pruebas y
# SpotBugs. Así el release no depende del Java instalado en el host.
docker build --platform linux/amd64 --build-arg APP_VERSION="$version" \
  -t "gessec-backend:release-check" "$root_dir/backend"
dotnet test "$root_dir/frontend/centralita.Tests/centralita.Tests.csproj" --nologo -v:minimal
dotnet test "$root_dir/frontend/centralita.Shared.Tests/centralita.Shared.Tests.csproj" --nologo -v:minimal
dotnet test "$root_dir/frontend/centralita.ApiClient.Tests/centralita.ApiClient.Tests.csproj" --nologo -v:minimal
dotnet test "$root_dir/frontend/centralita.Web.Tests/centralita.Web.Tests.csproj" --nologo -v:minimal -m:1
dotnet build "$root_dir/frontend/centralita/centralita.csproj" -c Release --no-restore --nologo
dotnet build "$root_dir/frontend/centralita.Web/centralita.Web.csproj" -c Release --no-restore --nologo
dotnet list "$root_dir/frontend/centralita.Web/centralita.Web.csproj" package --vulnerable --include-transitive
git -C "$root_dir" diff --check
"$root_dir/scripts/release/verificar_entradas.sh"
bash -n "$root_dir/scripts/server/actualizar_gessec.sh"
docker compose -f "$root_dir/docker-compose.yml" config --no-interpolate >/dev/null
BACKEND_IMAGE=ghcr.io/example/backend:test \
REPORTS_IMAGE=ghcr.io/example/reports:test \
TRAEFIK_IMAGE=traefik:test \
SPRING_DATASOURCE_URL=jdbc:postgresql://postgres.example.com:5432/gessec \
SPRING_DATASOURCE_USERNAME=gessec \
SPRING_DATASOURCE_PASSWORD=test \
REPORTS_DB_HOST=postgres.example.com \
REPORTS_DB_PORT=5432 \
REPORTS_DB_NAME=gessec \
REPORTS_DB_USER=gessec_reports \
REPORTS_DB_PASSWORD=test \
BACKEND_PUBLIC_HOST=api.example.com \
MQTT_PUBLIC_HOST=mqtt.example.com \
LETSENCRYPT_EMAIL=admin@example.com \
  docker compose --profile observability -f "$root_dir/compose.prod.yml" config >/dev/null
# La etapa validation instala Ruff/Pytest y ejecuta ambas comprobaciones dentro
# de Python 3.12, sin depender del Python del host.
docker build --platform linux/amd64 --target validation \
  -t "gessec-informes:release-check" "$root_dir/reports"
docker build --platform linux/amd64 \
  -t "gessec-traefik:release-check" "$root_dir/docker/traefik"
trivy image --severity HIGH,CRITICAL --exit-code 1 --scanners vuln \
  "gessec-backend:release-check"
trivy image --severity HIGH,CRITICAL --exit-code 1 --scanners vuln \
  "gessec-informes:release-check"
trivy image --severity HIGH,CRITICAL --exit-code 1 --scanners vuln \
  "gessec-traefik:release-check"
# Son imágenes oficiales externas que no construye este repositorio. Se informa
# de sus hallazgos sin bloquear el release; permanecen ligadas a localhost.
trivy image --severity HIGH,CRITICAL --exit-code 0 --scanners vuln \
  "prom/prometheus:v3.13.1"
trivy image --severity HIGH,CRITICAL --exit-code 0 --scanners vuln \
  "grafana/grafana:13.1.4"

git -C "$root_dir" tag -a "v$version" -m "Release v$version"
if ! git -C "$root_dir" push --atomic origin "$branch" "refs/tags/v$version"; then
  git -C "$root_dir" tag -d "v$version"
  exit 1
fi

echo "Release v$version solicitada. GitHub Actions publicará Desktop, Web, servidor, imágenes, firmas y SBOM."
