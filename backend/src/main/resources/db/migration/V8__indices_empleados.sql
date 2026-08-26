CREATE INDEX IF NOT EXISTS idx_disponibilidad_empleado_fechas
    ON disponibilidad (empleado_id, fecha_inicio DESC, fecha_fin);

CREATE INDEX IF NOT EXISTS idx_habilitaciones_empleado_caducidad
    ON habilitaciones (empleado_id, fecha_caducidad DESC);
