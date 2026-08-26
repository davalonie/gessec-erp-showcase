-- Los valores históricos se escribieron como hora civil Europe/Madrid.
-- timestamptz conserva el instante; PostgreSQL lo almacena internamente en UTC.
ALTER TABLE eventos ALTER COLUMN momento TYPE TIMESTAMPTZ(6)
  USING momento AT TIME ZONE 'Europe/Madrid';
ALTER TABLE actualizaciones_kilometraje ALTER COLUMN momento TYPE TIMESTAMPTZ(6)
  USING momento AT TIME ZONE 'Europe/Madrid';
ALTER TABLE alarmas_activas ALTER COLUMN ultimo_disparo TYPE TIMESTAMPTZ(6)
  USING ultimo_disparo AT TIME ZONE 'Europe/Madrid';
ALTER TABLE incidencias ALTER COLUMN momento_aceptacion_alerta TYPE TIMESTAMPTZ(6)
  USING momento_aceptacion_alerta AT TIME ZONE 'Europe/Madrid';
ALTER TABLE incidencias ALTER COLUMN momento_llegada_lugar TYPE TIMESTAMPTZ(6)
  USING momento_llegada_lugar AT TIME ZONE 'Europe/Madrid';
ALTER TABLE incidencias ALTER COLUMN momento_resolucion TYPE TIMESTAMPTZ(6)
  USING momento_resolucion AT TIME ZONE 'Europe/Madrid';
