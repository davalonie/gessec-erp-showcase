-- Línea base de tiempo de ejecución dentro de PostgreSQL.
-- Solo ejecuta SELECT y escribe resultados en una tabla temporal de la sesión.
-- Uso:
-- psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts/performance/benchmark_p95.sql
\set ON_ERROR_STOP on

BEGIN READ WRITE;

CREATE TEMP TABLE benchmark_resultados (
    consulta TEXT NOT NULL,
    milisegundos DOUBLE PRECISION NOT NULL
) ON COMMIT DROP;

DO $benchmark$
DECLARE
    inicio TIMESTAMPTZ;
BEGIN
    -- Cinco ejecuciones de calentamiento para poblar las cachés normales.
    FOR iteracion IN 1..5 LOOP
        PERFORM i.id
        FROM incidencias i
        JOIN eventos e ON e.id = i.evento_id
        WHERE i.estado IN ('PENDIENTE', 'ASIGNADA', 'EN_LUGAR')
        ORDER BY i.id
        LIMIT 20;

        PERFORM p.id
        FROM patrullas p
        JOIN turnos t ON t.id = p.turno_id
        WHERE t.fecha_inicio BETWEEN CURRENT_DATE - 7 AND CURRENT_DATE + 7
        ORDER BY t.fecha_inicio, p.id
        LIMIT 100;

        PERFORM a.id
        FROM alarmas a
        JOIN zonas z ON z.id = a.zona_id
        JOIN urbanizaciones u ON u.id = z.urbanizacion_id
        WHERE u.nombre ILIKE '%ci%'
        LIMIT 20;
    END LOOP;

    FOR iteracion IN 1..100 LOOP
        inicio := clock_timestamp();
        PERFORM i.id
        FROM incidencias i
        JOIN eventos e ON e.id = i.evento_id
        WHERE i.estado IN ('PENDIENTE', 'ASIGNADA', 'EN_LUGAR')
        ORDER BY i.id
        LIMIT 20;
        INSERT INTO benchmark_resultados VALUES
            ('incidencias_activas', EXTRACT(EPOCH FROM clock_timestamp() - inicio) * 1000);

        inicio := clock_timestamp();
        PERFORM p.id
        FROM patrullas p
        JOIN turnos t ON t.id = p.turno_id
        WHERE t.fecha_inicio BETWEEN CURRENT_DATE - 7 AND CURRENT_DATE + 7
        ORDER BY t.fecha_inicio, p.id
        LIMIT 100;
        INSERT INTO benchmark_resultados VALUES
            ('patrullas_proximas', EXTRACT(EPOCH FROM clock_timestamp() - inicio) * 1000);

        inicio := clock_timestamp();
        PERFORM a.id
        FROM alarmas a
        JOIN zonas z ON z.id = a.zona_id
        JOIN urbanizaciones u ON u.id = z.urbanizacion_id
        WHERE u.nombre ILIKE '%ci%'
        LIMIT 20;
        INSERT INTO benchmark_resultados VALUES
            ('alarmas_por_urbanizacion', EXTRACT(EPOCH FROM clock_timestamp() - inicio) * 1000);
    END LOOP;
END
$benchmark$;

SELECT consulta,
       count(*) AS muestras,
       round(avg(milisegundos)::numeric, 3) AS media_ms,
       round(percentile_cont(0.50) WITHIN GROUP (ORDER BY milisegundos)::numeric, 3) AS p50_ms,
       round(percentile_cont(0.95) WITHIN GROUP (ORDER BY milisegundos)::numeric, 3) AS p95_ms,
       round(max(milisegundos)::numeric, 3) AS max_ms
FROM benchmark_resultados
GROUP BY consulta
ORDER BY consulta;

ROLLBACK;
