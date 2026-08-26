-- Relaciones recorridas por los listados y sus filtros. PostgreSQL no crea
-- automáticamente índices para las columnas que solo son claves foráneas.
CREATE INDEX IF NOT EXISTS idx_alarmas_zona_id ON alarmas (zona_id);
CREATE INDEX IF NOT EXISTS idx_alarmas_tipo_activa_id ON alarmas (tipo_alarma, activa, id);
CREATE INDEX IF NOT EXISTS idx_alarmas_activacion_manual_id ON alarmas (activacion_manual, id);

CREATE INDEX IF NOT EXISTS idx_zonas_urbanizacion_id ON zonas (urbanizacion_id);
CREATE INDEX IF NOT EXISTS idx_alarmas_activas_alarma_id ON alarmas_activas (alarma_id);
CREATE INDEX IF NOT EXISTS idx_alarmas_activas_estado_id ON alarmas_activas (estado_activacion, id DESC);

CREATE INDEX IF NOT EXISTS idx_llamadas_operador_id ON llamadas (operador_id);
CREATE INDEX IF NOT EXISTS idx_patrullas_turno_id ON patrullas (turno_id);
CREATE INDEX IF NOT EXISTS idx_patrullas_urbanizacion_id ON patrullas (urbanizacion_id);
CREATE INDEX IF NOT EXISTS idx_patrullas_vehiculo_id ON patrullas (vehiculo_id);
CREATE INDEX IF NOT EXISTS idx_patrullas_vigilante_jefe_id ON patrullas (vigilante_jefe_id);
CREATE INDEX IF NOT EXISTS idx_incidencias_patrulla_abierta
    ON incidencias (patrulla_id) WHERE momento_llegada_lugar IS NULL;
CREATE INDEX IF NOT EXISTS idx_incidencias_zona_id ON incidencias (zona_id);
CREATE INDEX IF NOT EXISTS idx_incidencias_tipo_prioridad_id ON incidencias (tipo, prioridad, id DESC);
