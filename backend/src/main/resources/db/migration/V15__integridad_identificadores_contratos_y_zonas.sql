-- La migración se detiene deliberadamente ante duplicados: una persona o un
-- vehículo no se puede fusionar de manera segura sin decisión humana.
DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM empleados GROUP BY upper(regexp_replace(nif, '\s+', '', 'g')) HAVING count(*) > 1)
     OR EXISTS (SELECT 1 FROM residentes GROUP BY upper(regexp_replace(nif, '\s+', '', 'g')) HAVING count(*) > 1)
     OR EXISTS (SELECT 1 FROM vehiculos GROUP BY upper(regexp_replace(matricula, '[^[:alnum:]]', '', 'g')) HAVING count(*) > 1)
  THEN
    RAISE EXCEPTION 'Hay NIF o matrículas duplicados tras normalizar; corríjalos antes de migrar';
  END IF;
END $$;

UPDATE empleados SET nif = upper(regexp_replace(nif, '\s+', '', 'g'));
UPDATE residentes SET nif = upper(regexp_replace(nif, '\s+', '', 'g'));
UPDATE vehiculos SET matricula = upper(regexp_replace(matricula, '[^[:alnum:]]', '', 'g'));

CREATE UNIQUE INDEX ux_empleados_nif_normalizado ON empleados (upper(regexp_replace(nif, '\s+', '', 'g')));
CREATE UNIQUE INDEX ux_residentes_nif_normalizado ON residentes (upper(regexp_replace(nif, '\s+', '', 'g')));
CREATE UNIQUE INDEX ux_vehiculos_matricula_normalizada ON vehiculos (upper(regexp_replace(matricula, '[^[:alnum:]]', '', 'g')));

CREATE EXTENSION IF NOT EXISTS btree_gist;
ALTER TABLE contratos ADD CONSTRAINT contratos_vigencia_no_solapada
  EXCLUDE USING gist (urbanizacion_id WITH =, daterange(fecha_contratacion, fecha_fin, '[]') WITH &&);

ALTER TABLE zonas ADD COLUMN tipo_zona VARCHAR(12);
UPDATE zonas z SET tipo_zona = CASE
  WHEN EXISTS (SELECT 1 FROM residencias r WHERE r.id=z.id)
   AND NOT EXISTS (SELECT 1 FROM zonas_comunes c WHERE c.id=z.id) THEN 'RESIDENCIA'
  WHEN EXISTS (SELECT 1 FROM zonas_comunes c WHERE c.id=z.id)
   AND NOT EXISTS (SELECT 1 FROM residencias r WHERE r.id=z.id) THEN 'COMUN'
  ELSE NULL END;
DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM zonas WHERE tipo_zona IS NULL) THEN
    RAISE EXCEPTION 'Hay zonas sin subtipo único; corríjalas antes de migrar';
  END IF;
END $$;
ALTER TABLE zonas ALTER COLUMN tipo_zona SET NOT NULL;
ALTER TABLE zonas ADD CONSTRAINT zonas_tipo_check CHECK (tipo_zona IN ('RESIDENCIA', 'COMUN'));

ALTER TABLE disponibilidad ADD CONSTRAINT disponibilidad_fechas_check
  CHECK (fecha_fin IS NULL OR fecha_fin >= fecha_inicio);
ALTER TABLE habilitaciones ADD CONSTRAINT habilitaciones_fechas_check
  CHECK (fecha_caducidad >= fecha_obtencion);
ALTER TABLE llamadas ADD CONSTRAINT llamadas_duracion_check CHECK (duracion >= 0);
ALTER TABLE actualizaciones_kilometraje ADD CONSTRAINT actualizaciones_km_check CHECK (kilometros >= 0);

-- Una hora final anterior representa un turno que finaliza al día siguiente.
COMMENT ON COLUMN turnos.hora_fin IS
  'Hora local configurada; si es menor o igual que hora_inicio, el turno termina al día siguiente';

CREATE INDEX ix_actualizaciones_kilometraje_turno ON actualizaciones_kilometraje(turno_id);
CREATE INDEX ix_disponibilidad_empleado ON disponibilidad(empleado_id);
CREATE INDEX ix_habilitaciones_empleado ON habilitaciones(empleado_id);

-- Asocia las secuencias existentes a sus columnas para que dumps/restores y
-- borrados de tabla mantengan correctamente su ciclo de vida.
ALTER SEQUENCE empleado_id_seq OWNED BY empleados.id;
ALTER SEQUENCE residente_id_seq OWNED BY residentes.id;
ALTER SEQUENCE vehiculo_id_seq OWNED BY vehiculos.id;
ALTER SEQUENCE zona_id_seq OWNED BY zonas.id;
ALTER SEQUENCE contrato_id_seq OWNED BY contratos.id;
ALTER SEQUENCE incidencia_id_seq OWNED BY incidencias.id;
