CREATE INDEX IF NOT EXISTS idx_contratos_urbanizacion_fechas
    ON contratos (urbanizacion_id, fecha_fin DESC, fecha_contratacion);
