-- Hasta V11, la llegada al lugar se utilizaba también como cierre.
ALTER TABLE incidencias
    ADD COLUMN estado VARCHAR(20) NOT NULL DEFAULT 'PENDIENTE',
    ADD COLUMN momento_resolucion TIMESTAMP(6),
    ADD COLUMN resuelta_por_cuenta_id BIGINT REFERENCES cuentas(id),
    ADD COLUMN origen_resolucion VARCHAR(20);

UPDATE incidencias
SET estado = CASE
        WHEN momento_llegada_lugar IS NOT NULL THEN 'RESUELTA'
        WHEN patrulla_id IS NOT NULL THEN 'ASIGNADA'
        ELSE 'PENDIENTE'
    END,
    momento_resolucion = momento_llegada_lugar,
    informe_resolucion = CASE
        WHEN momento_llegada_lugar IS NOT NULL AND
             (informe_resolucion IS NULL OR btrim(informe_resolucion) = '')
        THEN 'Resolución migrada sin informe histórico'
        ELSE informe_resolucion
    END,
    origen_resolucion = CASE WHEN momento_llegada_lugar IS NOT NULL THEN 'SISTEMA' ELSE NULL END;

-- En el esquema histórico `momento_llegada_lugar` también se utilizaba para
-- cerrar incidencias sin desplazamiento. La fecha ya se ha copiado arriba a
-- `momento_resolucion`; si nunca hubo patrulla no representa una llegada real
-- y debe quedar nula para conservar correctamente ambos conceptos.
UPDATE incidencias
SET momento_llegada_lugar = NULL
WHERE momento_llegada_lugar IS NOT NULL
  AND patrulla_id IS NULL;

ALTER TABLE incidencias
    ADD CONSTRAINT incidencias_estado_check
        CHECK (estado IN ('PENDIENTE', 'ASIGNADA', 'EN_LUGAR', 'RESUELTA', 'CANCELADA')),
    ADD CONSTRAINT incidencias_origen_resolucion_check
        CHECK (origen_resolucion IS NULL OR origen_resolucion IN ('CENTRALITA', 'MOVIL', 'SISTEMA')),
    ADD CONSTRAINT incidencias_resolucion_coherente_check
        CHECK ((estado <> 'RESUELTA') OR
               (momento_resolucion IS NOT NULL AND informe_resolucion IS NOT NULL
                AND btrim(informe_resolucion) <> '' AND origen_resolucion IS NOT NULL)),
    ADD CONSTRAINT incidencias_llegada_coherente_check
        CHECK (momento_llegada_lugar IS NULL OR patrulla_id IS NOT NULL);

CREATE UNIQUE INDEX ux_incidencias_evento ON incidencias (evento_id);
CREATE UNIQUE INDEX ux_incidencias_patrulla_activa ON incidencias (patrulla_id)
    WHERE patrulla_id IS NOT NULL AND estado IN ('ASIGNADA', 'EN_LUGAR');
-- Las filas repetidas de la tabla puente son equivalentes; conservar una no
-- pierde información y permite imponer la clave primaria.
DELETE FROM patrulla_vigilantes a
USING patrulla_vigilantes b
WHERE a.ctid < b.ctid
  AND a.patrulla_id = b.patrulla_id
  AND a.vigilante_id = b.vigilante_id;
ALTER TABLE patrulla_vigilantes
    ADD CONSTRAINT patrulla_vigilantes_pk PRIMARY KEY (patrulla_id, vigilante_id);

ALTER TABLE patrullas
    ADD CONSTRAINT patrullas_latitud_check CHECK (latitud IS NULL OR latitud BETWEEN -90 AND 90),
    ADD CONSTRAINT patrullas_longitud_check CHECK (longitud IS NULL OR longitud BETWEEN -180 AND 180);
ALTER TABLE alarmas
    ADD CONSTRAINT alarmas_latitud_check CHECK (latitud IS NULL OR latitud BETWEEN -90 AND 90),
    ADD CONSTRAINT alarmas_longitud_check CHECK (longitud IS NULL OR longitud BETWEEN -180 AND 180);
ALTER TABLE contratos
    ADD CONSTRAINT contratos_fechas_check CHECK (fecha_fin >= fecha_contratacion),
    ADD CONSTRAINT contratos_cantidades_check CHECK (
        num_min_patrullas_semanales >= 0 AND tiempo_respuesta >= 0 AND penalizacion_economica >= 0);
ALTER TABLE turnos
    ADD CONSTRAINT turnos_actualizaciones_check
        CHECK (cantidad_actualizaciones_km IS NULL OR cantidad_actualizaciones_km >= 0);
