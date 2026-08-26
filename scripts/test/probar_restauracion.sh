#!/usr/bin/env bash
set -euo pipefail

: "${DATABASE_URL:?Define DATABASE_URL sobre una base de prueba; nunca producción}"
case "$DATABASE_URL" in
  *prod*|*production*) echo "Se rechaza una URL que parece de producción" >&2; exit 2 ;;
esac

tmp_dir="$(mktemp -d)"
trap 'rm -rf "$tmp_dir"' EXIT
dump="$tmp_dir/gessec.dump"
pg_dump --format=custom --no-owner --no-acl "$DATABASE_URL" --file="$dump"

: "${RESTORE_DATABASE_URL:?Define RESTORE_DATABASE_URL sobre una base vacía temporal}"
pg_restore --clean --if-exists --no-owner --no-acl --dbname="$RESTORE_DATABASE_URL" "$dump"
psql "$RESTORE_DATABASE_URL" -v ON_ERROR_STOP=1 -Atc \
  "SELECT count(*) FROM information_schema.tables WHERE table_schema='public'" | grep -Eq '^[1-9][0-9]*$'
psql "$RESTORE_DATABASE_URL" -v ON_ERROR_STOP=1 -f \
  backend/src/main/resources/db/migration/V20__validar_esquema_critico.sql
echo "Restauración y esquema crítico verificados"
