-- Ejecutar una vez como administrador antes del primer despliegue externo:
-- psql "$ADMIN_DATABASE_URL" -v report_password='valor-seguro' -f scripts/db/crear_usuario_informes.sql
SELECT format('CREATE ROLE gessec_report LOGIN PASSWORD %L', :'report_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'gessec_report') \gexec
ALTER ROLE gessec_report PASSWORD :'report_password';
SELECT format('GRANT CONNECT ON DATABASE %I TO gessec_report', current_database()) \gexec
GRANT USAGE ON SCHEMA public TO gessec_report;
-- Flyway V18 asigna los SELECT mínimos cuando las tablas ya existen.
