CREATE INDEX IF NOT EXISTS idx_turnos_fecha_horas
    ON turnos (fecha_inicio, hora_inicio, hora_fin);

CREATE INDEX IF NOT EXISTS idx_disponibilidad_fechas_empleado
    ON disponibilidad (fecha_inicio, fecha_fin, empleado_id)
    WHERE tipo_disponibilidad <> 'EN_ACTIVO';
