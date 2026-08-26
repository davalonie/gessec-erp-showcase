#!/usr/bin/env bash
set -euo pipefail

: "${REPORTS_DB_PASSWORD:?REPORTS_DB_PASSWORD es obligatoria para crear el rol de informes}"

psql --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  --set=report_password="$REPORTS_DB_PASSWORD" --set=db_name="$POSTGRES_DB" <<'SQL'
SELECT format('CREATE ROLE gessec_report LOGIN PASSWORD %L', :'report_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'gessec_report') \gexec
ALTER ROLE gessec_report PASSWORD :'report_password';
GRANT CONNECT ON DATABASE :"db_name" TO gessec_report;
GRANT USAGE ON SCHEMA public TO gessec_report;
SQL
