-- Ejecutar con psql sobre el dataset representativo:
-- psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts/performance/explain_listados.sql
\timing on

EXPLAIN (ANALYZE, BUFFERS, WAL, FORMAT TEXT)
SELECT i.id
FROM incidencias i
JOIN eventos e ON e.id = i.evento_id
WHERE i.estado IN ('PENDIENTE', 'ASIGNADA', 'EN_LUGAR')
ORDER BY i.id
LIMIT 20;

EXPLAIN (ANALYZE, BUFFERS, WAL, FORMAT TEXT)
WITH filtradas AS MATERIALIZED (
    SELECT p.id
    FROM patrullas p
    JOIN turnos t ON t.id = p.turno_id
    JOIN urbanizaciones u ON u.id = p.urbanizacion_id
    JOIN vehiculos v ON v.id = p.vehiculo_id
    JOIN empleados e ON e.id = p.vigilante_jefe_id
    WHERE p.en_alta = TRUE
), pagina AS (
    SELECT f.id
    FROM filtradas f
    ORDER BY f.id
    LIMIT 20 OFFSET 0
), total AS (
    SELECT COUNT(*) AS cantidad FROM filtradas
)
SELECT p.id, total.cantidad,
       vig.ids, vig.nombres, vig.apellidos,
       CASE
         WHEN CURRENT_TIMESTAMP < (t.fecha_inicio + t.hora_inicio) THEN 'Futuro'
         WHEN CURRENT_TIMESTAMP > (t.fecha_inicio + t.hora_fin
              + CASE WHEN t.hora_fin <= t.hora_inicio THEN INTERVAL '1 day' ELSE INTERVAL '0 day' END)
           THEN 'Caducado'
         WHEN EXISTS (SELECT 1 FROM incidencias i
                      WHERE i.patrulla_id = p.id
                        AND i.estado NOT IN ('RESUELTA', 'CANCELADA'))
           THEN 'En servicio ocupado'
         ELSE 'En servicio libre'
       END AS estado
FROM pagina pg
JOIN patrullas p ON p.id = pg.id
JOIN turnos t ON t.id = p.turno_id
CROSS JOIN total
LEFT JOIN LATERAL (
    SELECT ARRAY_AGG(ev.id ORDER BY ev.id) AS ids,
           ARRAY_AGG(ev.nombre ORDER BY ev.id) AS nombres,
           ARRAY_AGG(ev.apellidos ORDER BY ev.id) AS apellidos
    FROM patrulla_vigilantes pv
    JOIN empleados ev ON ev.id = pv.vigilante_id
    WHERE pv.patrulla_id = p.id
) vig ON TRUE
ORDER BY p.id;

EXPLAIN (ANALYZE, BUFFERS, WAL, FORMAT TEXT)
SELECT a.id
FROM alarmas a
JOIN zonas z ON z.id = a.zona_id
JOIN urbanizaciones u ON u.id = z.urbanizacion_id
WHERE u.nombre ILIKE '%ci%'
LIMIT 20;
