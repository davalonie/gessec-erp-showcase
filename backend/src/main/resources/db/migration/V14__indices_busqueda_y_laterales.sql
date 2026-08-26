CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE INDEX IF NOT EXISTS idx_urbanizaciones_nombre_trgm
    ON urbanizaciones USING gin (nombre gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_empleados_nombre_trgm
    ON empleados USING gin ((nombre || ' ' || apellidos) gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_empleados_nif_trgm
    ON empleados USING gin (nif gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_vehiculos_matricula_trgm
    ON vehiculos USING gin (matricula gin_trgm_ops);
CREATE INDEX IF NOT EXISTS idx_llamadas_telefono_trgm
    ON llamadas USING gin (telefono gin_trgm_ops);

CREATE INDEX IF NOT EXISTS idx_contratos_urbanizacion_vigencia
    ON contratos (urbanizacion_id, fecha_contratacion DESC, fecha_fin, id DESC);
-- V12 crea PK (patrulla_id, vigilante_id), adecuada para el LATERAL por patrulla.
