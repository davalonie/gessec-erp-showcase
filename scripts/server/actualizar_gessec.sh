#!/usr/bin/env bash
set -Eeuo pipefail

repo="${GESSEC_GITHUB_REPOSITORY:-davalonie/gessec-erp}"
install_dir="${GESSEC_INSTALL_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)}"
compose_project="gessec"
version="${1:-}"
mode="${2:-}"

if [[ ! "$version" =~ ^v?[0-9]+\.[0-9]+\.[0-9]+([.-][0-9A-Za-z.-]+)?$ ]] \
  || [[ -n "$mode" && "$mode" != "--check" ]]; then
  echo "Uso: $0 VERSION [--check]" >&2
  exit 2
fi
version="${version#v}"
tag="v$version"
asset="GESSEC_Servidor_${version}.zip"
manifest="release-manifest-${version}.json"
manifest_bundle="release-manifest-${version}.sigstore.json"

for command in awk cosign docker grep jq mktemp sed sha256sum unzip; do
  command -v "$command" >/dev/null || {
    echo "Falta el comando requerido: $command" >&2
    exit 1
  }
done
docker compose version >/dev/null

[[ -f "$install_dir/.env" ]] || {
  echo "No existe $install_dir/.env; esta herramienta solo actualiza instalaciones existentes." >&2
  exit 1
}
[[ -f "$install_dir/docker-compose.yml" ]] || {
  echo "No existe $install_dir/docker-compose.yml." >&2
  exit 1
}

lock_dir="$install_dir/.gessec-update.lock"
mkdir "$lock_dir" 2>/dev/null || {
  echo "Ya hay otra actualización en curso: $lock_dir" >&2
  exit 1
}
tmp_dir="$(mktemp -d)"
cleanup() {
  rm -rf "$tmp_dir"
  rmdir "$lock_dir" 2>/dev/null || true
}
trap cleanup EXIT

github_token="${GITHUB_TOKEN:-${GH_TOKEN:-}}"
echo "Descargando $tag desde $repo..."

download_with_token() {
  local token="$1"
  for command in curl jq; do
    command -v "$command" >/dev/null || {
      echo "Falta $command para descargar un release privado sin GitHub CLI." >&2
      return 1
    }
  done
  local api_headers=(
    --header "Accept: application/vnd.github+json"
    --header "Authorization: Bearer $token"
    --header "X-GitHub-Api-Version: 2022-11-28"
  )
  local release_json="$tmp_dir/release.json"
  if ! curl --fail --location --silent --show-error --retry 3 \
    "${api_headers[@]}" "https://api.github.com/repos/$repo/releases/tags/$tag" \
    -o "$release_json"; then
    return 1
  fi
  local release_asset asset_api_url
  for release_asset in "$asset" "$manifest" "$manifest_bundle" SHA256SUMS; do
    asset_api_url="$(jq -r --arg name "$release_asset" \
      '.assets[] | select(.name == $name) | .url' "$release_json")"
    [[ "$asset_api_url" == https://api.github.com/* ]] || {
      echo "El release $tag no contiene el asset $release_asset." >&2
      return 1
    }
    if ! curl --fail --location --silent --show-error --retry 3 \
      --header "Accept: application/octet-stream" \
      --header "Authorization: Bearer $token" \
      --header "X-GitHub-Api-Version: 2022-11-28" \
      "$asset_api_url" -o "$tmp_dir/$release_asset"; then
      echo "No se pudo descargar el asset privado $release_asset." >&2
      return 1
    fi
  done
}

download_public_release() {
  command -v curl >/dev/null || return 1
  rm -f "$tmp_dir/$asset" "$tmp_dir/$manifest" "$tmp_dir/$manifest_bundle" "$tmp_dir/SHA256SUMS"
  base_url="https://github.com/$repo/releases/download/$tag"
  curl_args=(--fail --location --silent --show-error --retry 3)
  local release_asset
  for release_asset in "$asset" "$manifest" "$manifest_bundle" SHA256SUMS; do
    curl "${curl_args[@]}" "$base_url/$release_asset" -o "$tmp_dir/$release_asset" || return 1
  done
}

prompt_for_github_token() {
  [[ -t 0 ]] || return 1
  echo "El release no es público o las credenciales actuales no tienen permiso." >&2
  echo "Introduzca un token de GitHub con permiso de lectura de Contents para $repo." >&2
  read -r -s -p "Token de GitHub (no se guardará): " github_token
  echo >&2
  [[ -n "$github_token" ]]
}

download_ok=false
if [[ -n "$github_token" ]]; then
  download_with_token "$github_token" && download_ok=true
elif command -v gh >/dev/null && gh auth status >/dev/null 2>&1; then
  gh release download "$tag" --repo "$repo" \
    --pattern "$asset" --pattern "$manifest" --pattern "$manifest_bundle" \
    --pattern SHA256SUMS --dir "$tmp_dir" && download_ok=true
else
  download_public_release && download_ok=true
fi

if [[ "$download_ok" != true ]] && prompt_for_github_token; then
  rm -f "$tmp_dir/$asset" "$tmp_dir/$manifest" "$tmp_dir/$manifest_bundle" \
    "$tmp_dir/SHA256SUMS" "$tmp_dir/release.json"
  download_with_token "$github_token" && download_ok=true
fi

if [[ "$download_ok" != true ]]; then
  if [[ ! -t 0 ]]; then
    echo "No se puede pedir el token porque la ejecución no es interactiva." >&2
    echo "Defina GITHUB_TOKEN o GH_TOKEN con permiso Contents: read." >&2
  else
    echo "No se pudo descargar $tag. Compruebe el token y su permiso Contents: read." >&2
  fi
  exit 1
fi

release_public_key="$tmp_dir/gessec-release-cosign.pub"
cat > "$release_public_key" <<'EOF'
-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEqw7e4qWgBXYm/aWibthpL72qSO6v
RWRfFZmTBXc0r5H7QbbCpXny0GBkKdUQpyQqG7ZaHp+BWZfvYh60a42mUw==
-----END PUBLIC KEY-----
EOF
expected_identity="https://github.com/$repo/.github/workflows/release.yml@refs/tags/$tag"
if ! cosign verify-blob --key "$release_public_key" \
  --bundle "$tmp_dir/$manifest_bundle" "$tmp_dir/$manifest" >/dev/null 2>&1 \
  && ! cosign verify-blob \
    --bundle "$tmp_dir/$manifest_bundle" \
    --certificate-identity "$expected_identity" \
    --certificate-oidc-issuer "https://token.actions.githubusercontent.com" \
    "$tmp_dir/$manifest" >/dev/null 2>&1; then
  echo "La firma del manifest de la release no es válida; se cancela la actualización." >&2
  exit 1
fi
[[ "$(jq -r '.schemaVersion' "$tmp_dir/$manifest")" == "1" \
  && "$(jq -r '.version' "$tmp_dir/$manifest")" == "$version" \
  && "$(jq -r '.repository' "$tmp_dir/$manifest")" == "$repo" ]] || {
  echo "El manifest firmado no corresponde a $repo $tag." >&2
  exit 1
}
expected_checksum="$(jq -r --arg asset "$asset" '.artifacts[$asset].sha256 // empty' \
  "$tmp_dir/$manifest")"
[[ "$expected_checksum" =~ ^[0-9a-fA-F]{64}$ ]] || {
  echo "El manifest firmado no contiene una suma válida para $asset." >&2
  exit 1
}
actual_checksum="$(sha256sum "$tmp_dir/$asset" | awk '{print $1}')"
[[ "$actual_checksum" == "$expected_checksum" ]] || {
  echo "La suma SHA-256 del paquete no coincide; se cancela la actualización." >&2
  exit 1
}

staging_dir="$tmp_dir/server"
mkdir "$staging_dir"
unzip -q "$tmp_dir/$asset" -d "$staging_dir"
for required in docker-compose.yml .env.example docker; do
  [[ -e "$staging_dir/$required" ]] || {
    echo "El paquete no contiene $required." >&2
    exit 1
  }
done

pending_env="$install_dir/.env.nuevas-$tag"
: > "$pending_env"
while IFS= read -r line; do
  if [[ "$line" =~ ^([A-Za-z_][A-Za-z0-9_]*)= ]]; then
    key="${BASH_REMATCH[1]}"
    case "$key" in
      BACKEND_IMAGE|REPORTS_IMAGE|TRAEFIK_IMAGE) continue ;;
    esac
    if ! grep -qE "^${key}=" "$install_dir/.env"; then
      printf '%s\n' "$line" >> "$pending_env"
    fi
  fi
done < "$staging_dir/.env.example"

if [[ -s "$pending_env" ]]; then
  {
    echo "La versión $tag necesita variables nuevas."
    echo "Revise $pending_env, añádalas a $install_dir/.env y vuelva a ejecutar el actualizador."
  } >&2
  exit 3
fi
rm -f "$pending_env"

next_env="$tmp_dir/.env.next"
cp "$install_dir/.env" "$next_env"
for key in BACKEND_IMAGE REPORTS_IMAGE TRAEFIK_IMAGE; do
  template_line="$(grep -E "^${key}=" "$staging_dir/.env.example")"
  value="${template_line#*=}"
  [[ -n "$value" && "$value" != CAMBIAR_* ]] || {
    echo "El release no contiene un digest válido para $key." >&2
    exit 1
  }
  awk -v key="$key" -v value="$value" '
    BEGIN { found = 0 }
    index($0, key "=") == 1 { print key "=" value; found = 1; next }
    { print }
    END { if (!found) print key "=" value }
  ' "$next_env" > "$next_env.tmp"
  mv "$next_env.tmp" "$next_env"
done

datasource_url="$(grep -E '^SPRING_DATASOURCE_URL=' "$next_env" | tail -n 1 | cut -d= -f2-)"
reports_db_host="$(grep -E '^REPORTS_DB_HOST=' "$next_env" | tail -n 1 | cut -d= -f2-)"
if [[ "$datasource_url" == *"//db:"* || "$reports_db_host" == "db" ]]; then
  echo "El .env todavía apunta al PostgreSQL interno 'db'." >&2
  echo "Configure SPRING_DATASOURCE_URL y REPORTS_DB_HOST con la base externa." >&2
  exit 1
fi

docker compose --project-name "$compose_project" --profile observability --env-file "$next_env" \
  -f "$staging_dir/docker-compose.yml" config --quiet

if [[ "$mode" == "--check" ]]; then
  echo "La instalación está preparada para actualizarse a $tag."
  echo "No se ha modificado ningún archivo ni contenedor (--check)."
  exit 0
fi

if [[ -n "${GHCR_TOKEN:-}" ]]; then
  printf '%s' "$GHCR_TOKEN" | docker login ghcr.io \
    --username "${GHCR_USERNAME:-davalonie}" --password-stdin >/dev/null
fi

# Se descargan todas las imágenes antes de sustituir la configuración activa.
# Así, un fallo de autenticación o red no obliga a ejecutar el rollback.
docker compose --project-name "$compose_project" --profile observability --env-file "$next_env" \
  -f "$staging_dir/docker-compose.yml" pull

timestamp="$(date -u +%Y%m%dT%H%M%SZ)"
backup_dir="$install_dir/backups/update-$timestamp"
mkdir -p "$backup_dir/config"
cp -a "$install_dir/docker-compose.yml" "$install_dir/.env" "$backup_dir/config/"
for path in README.md .env.example actualizar.sh; do
  [[ -e "$install_dir/$path" ]] && cp -a "$install_dir/$path" "$backup_dir/config/"
done
mkdir -p "$backup_dir/config/docker"
for path in config observability; do
  [[ -e "$install_dir/docker/$path" ]] \
    && cp -a "$install_dir/docker/$path" "$backup_dir/config/docker/"
done

echo "Instalando la configuración de $tag..."
cp -a "$staging_dir/docker-compose.yml" "$install_dir/docker-compose.yml"
cp -a "$staging_dir/.env.example" "$install_dir/.env.example"
mkdir -p "$install_dir/docker"
cp -a "$staging_dir/docker/." "$install_dir/docker/"
for path in README.md actualizar.sh; do
  [[ -f "$staging_dir/$path" ]] && cp -a "$staging_dir/$path" "$install_dir/$path"
done
cp "$next_env" "$install_dir/.env"
chmod 600 "$install_dir/.env"

rollback_config() {
  echo "La actualización falló; restaurando la configuración anterior..." >&2
  cp -a "$backup_dir/config/docker-compose.yml" "$install_dir/docker-compose.yml"
  cp -a "$backup_dir/config/.env" "$install_dir/.env"
  [[ -d "$backup_dir/config/docker" ]] && cp -a "$backup_dir/config/docker/." "$install_dir/docker/"
  docker compose --project-name "$compose_project" --profile observability --env-file "$install_dir/.env" \
    -f "$install_dir/docker-compose.yml" \
    up -d --remove-orphans --wait --wait-timeout 180 || true
  echo "Configuración restaurada desde $backup_dir." >&2
}

if ! docker compose --project-name "$compose_project" --profile observability --env-file "$install_dir/.env" \
  -f "$install_dir/docker-compose.yml" \
  up -d --remove-orphans --wait --wait-timeout 180; then
  rollback_config
  exit 1
fi

# Las instalaciones anteriores podían dejar duplicados de la aplicación bajo
# el proyecto implícito "dav-ale". No se hace `compose down` porque ese mismo
# proyecto puede alojar Prometheus y Grafana; solo se retiran los servicios que
# ya han sido sustituidos y comprobados en el proyecto GESSEC.
legacy_project="dav-ale"
for legacy_service in backend rabbitmq informes db; do
  mapfile -t legacy_containers < <(docker ps -aq \
    --filter "label=com.docker.compose.project=$legacy_project" \
    --filter "label=com.docker.compose.service=$legacy_service")
  if (( ${#legacy_containers[@]} > 0 )); then
    echo "Retirando $legacy_project/$legacy_service sustituido..."
    docker rm --force "${legacy_containers[@]}" >/dev/null
  fi
done

printf '%s\n' "$tag" > "$install_dir/.gessec-version"
docker compose --project-name "$compose_project" --profile observability --env-file "$install_dir/.env" \
  -f "$install_dir/docker-compose.yml" ps
echo "GESSEC actualizado correctamente a $tag."
echo "Backup previo: $backup_dir"
