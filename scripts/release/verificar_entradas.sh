#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

# Fuentes estáticas consumidas por release.yml. Mantener esta lista junto al
# empaquetado evita descubrir archivos borrados después de crear el tag.
required_paths=(
  ".env.example"
  "README.md"
  "backend/Dockerfile"
  "compose.prod.yml"
  "docker-compose.yml"
  "docker/config/enabled_plugins"
  "docker/config/rabbitmq.conf"
  "docker/config/traefik"
  "docker/observability"
  "docker/traefik/Dockerfile"
  "frontend/centralita/centralita.csproj"
  "frontend/centralita.ApiClient.Tests/centralita.ApiClient.Tests.csproj"
  "frontend/centralita.Shared.Tests/centralita.Shared.Tests.csproj"
  "frontend/centralita.Tests/centralita.Tests.csproj"
  "frontend/centralita.Web/centralita.Web.csproj"
  "frontend/centralita.Web.Tests/centralita.Web.Tests.csproj"
  "reports/Dockerfile"
  "scripts/server/actualizar_gessec.sh"
)

missing=0
for path in "${required_paths[@]}"; do
  if [[ ! -e "$root_dir/$path" ]]; then
    echo "Falta una entrada requerida por la release: $path" >&2
    missing=1
  fi
done

(( missing == 0 )) || exit 1
echo "Entradas estáticas de la release verificadas."
