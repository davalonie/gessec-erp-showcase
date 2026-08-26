-- Un único turno canónico por fecha y tipo, siempre en franjas de seis horas.
UPDATE turnos SET
  hora_inicio = CASE tipo_de_turno
    WHEN 'MADRUGADA' THEN TIME '00:00' WHEN 'MANANA' THEN TIME '06:00'
    WHEN 'TARDE' THEN TIME '12:00' WHEN 'NOCHE' THEN TIME '18:00' END,
  hora_fin = CASE tipo_de_turno
    WHEN 'MADRUGADA' THEN TIME '06:00' WHEN 'MANANA' THEN TIME '12:00'
    WHEN 'TARDE' THEN TIME '18:00' WHEN 'NOCHE' THEN TIME '00:00' END;

WITH canonicos AS (
  SELECT fecha_inicio, tipo_de_turno, min(id) AS id FROM turnos GROUP BY fecha_inicio, tipo_de_turno
)
UPDATE patrullas p SET turno_id = c.id
FROM turnos t JOIN canonicos c USING (fecha_inicio, tipo_de_turno)
WHERE p.turno_id = t.id AND p.turno_id <> c.id;

WITH canonicos AS (
  SELECT fecha_inicio, tipo_de_turno, min(id) AS id FROM turnos GROUP BY fecha_inicio, tipo_de_turno
)
UPDATE actualizaciones_kilometraje a SET turno_id = c.id
FROM turnos t JOIN canonicos c USING (fecha_inicio, tipo_de_turno)
WHERE a.turno_id = t.id AND a.turno_id <> c.id;

DELETE FROM turnos t USING turnos conservar
WHERE t.fecha_inicio = conservar.fecha_inicio
  AND t.tipo_de_turno = conservar.tipo_de_turno
  AND t.id > conservar.id;

CREATE UNIQUE INDEX ux_turnos_fecha_tipo ON turnos(fecha_inicio, tipo_de_turno);
