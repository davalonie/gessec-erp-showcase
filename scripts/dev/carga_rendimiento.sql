\set ON_ERROR_STOP on

BEGIN;

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM urbanizaciones WHERE nombre = 'PERF_CARGA_20260812') THEN
        RAISE EXCEPTION 'La carga PERF_CARGA_20260812 ya existe';
    END IF;
END $$;

-- Sincroniza las secuencias con los datos que ya haya en la base.
SELECT setval('urbanizacion_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM urbanizaciones), 0), 1),
              COALESCE((SELECT MAX(id) FROM urbanizaciones), 0) > 0);
SELECT setval('zona_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM zonas), 0), 1),
              COALESCE((SELECT MAX(id) FROM zonas), 0) > 0);
SELECT setval('residente_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM residentes), 0), 1),
              COALESCE((SELECT MAX(id) FROM residentes), 0) > 0);
SELECT setval('vehiculo_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM vehiculos), 0), 1),
              COALESCE((SELECT MAX(id) FROM vehiculos), 0) > 0);
SELECT setval('turno_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM turnos), 0), 1),
              COALESCE((SELECT MAX(id) FROM turnos), 0) > 0);
SELECT setval('patrulla_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM patrullas), 0), 1),
              COALESCE((SELECT MAX(id) FROM patrullas), 0) > 0);
SELECT setval('alarma_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM alarmas), 0), 1),
              COALESCE((SELECT MAX(id) FROM alarmas), 0) > 0);
SELECT setval('evento_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM eventos), 0), 1),
              COALESCE((SELECT MAX(id) FROM eventos), 0) > 0);
SELECT setval('incidencia_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM incidencias), 0), 1),
              COALESCE((SELECT MAX(id) FROM incidencias), 0) > 0);

CREATE TEMP TABLE perf_ids (urbanizacion_id BIGINT, zona_id BIGINT, residencia_id BIGINT,
                            vehiculo_id BIGINT, turno_id BIGINT) ON COMMIT DROP;

WITH u AS (
    INSERT INTO urbanizaciones (id, nombre)
    VALUES (nextval('urbanizacion_id_seq'), 'PERF_CARGA_20260812') RETURNING id
), z AS (
    INSERT INTO zonas (id, urbanizacion_id)
    SELECT nextval('zona_id_seq'), id FROM u RETURNING id, urbanizacion_id
), r AS (
    INSERT INTO residencias (id, direccion)
    SELECT id, 'aaaaaaaa' FROM z RETURNING id
), v AS (
    INSERT INTO vehiculos (id, matricula, fecha_matriculacion, marca, modelo, detalles)
    VALUES (nextval('vehiculo_id_seq'), 'PERF001', CURRENT_DATE, 'aaaaaaaa', 'aaaaaaaa', 'PERF_CARGA_20260812')
    RETURNING id
), t AS (
    INSERT INTO turnos (id, fecha_inicio, hora_inicio, hora_fin, tipo_de_turno, cantidad_actualizaciones_km)
    VALUES (nextval('turno_id_seq'), CURRENT_DATE, TIME '00:00', TIME '23:59', 'MANANA', 0)
    RETURNING id
)
INSERT INTO perf_ids
SELECT u.id, z.id, r.id, v.id, t.id FROM u, z, r, v, t;

-- 20.000 residentes.
CREATE TEMP TABLE perf_residentes (numero INTEGER, id BIGINT, telefono TEXT) ON COMMIT DROP;
INSERT INTO perf_residentes
SELECT gs, nextval('residente_id_seq'), '6' || LPAD((gs % 100000000)::TEXT, 8, '0')
FROM generate_series(1, 20000) gs;
INSERT INTO residentes (id, nif, nombre, apellidos, telefono, residencia_id)
SELECT r.id, 'PERF' || r.numero, 'aaaaaaaa', 'aaaaaaaa',
       r.telefono, p.residencia_id
FROM perf_residentes r CROSS JOIN perf_ids p;

-- 500 alarmas.
CREATE TEMP TABLE perf_alarmas (numero INTEGER, id BIGINT) ON COMMIT DROP;
INSERT INTO perf_alarmas
SELECT gs, nextval('alarma_id_seq') FROM generate_series(1, 500) gs;
INSERT INTO alarmas (id, zona_id, tipo_alarma, activacion_manual, activa, latitud, longitud)
SELECT a.id, p.zona_id,
       (ARRAY['PANICO','INCENDIO','HUMO','INTRUSION','ASISTENCIA_MEDICA','AVERIA_TECNICA','CAIDA','INACTIVIDAD','SENSOR','TEST'])[(a.numero % 10) + 1],
       a.numero % 2 = 0, a.numero % 5 <> 0, 40.0, -4.0
FROM perf_alarmas a CROSS JOIN perf_ids p;

-- 5.000 patrullas reutilizando vehículo, turno y vigilante.
CREATE TEMP TABLE perf_patrullas (numero INTEGER, id BIGINT) ON COMMIT DROP;
INSERT INTO perf_patrullas
SELECT gs, nextval('patrulla_id_seq') FROM generate_series(1, 5000) gs;
INSERT INTO patrullas (id, vehiculo_id, turno_id, urbanizacion_id, vigilante_jefe_id, latitud, longitud)
SELECT pp.id, p.vehiculo_id, p.turno_id, p.urbanizacion_id,
       (SELECT id FROM empleados WHERE tipo_empleado = 'VIGILANTE' ORDER BY id LIMIT 1), 40.0, -4.0
FROM perf_patrullas pp CROSS JOIN perf_ids p;

-- 20.000 llamadas y sus eventos.
CREATE TEMP TABLE perf_llamadas (numero INTEGER, evento_id BIGINT) ON COMMIT DROP;
INSERT INTO perf_llamadas
SELECT gs, nextval('evento_id_seq') FROM generate_series(1, 20000) gs;
INSERT INTO eventos (id, momento)
SELECT evento_id, NOW() - (numero || ' seconds')::INTERVAL FROM perf_llamadas;
INSERT INTO llamadas (id, operador_id, residente_id, telefono, descripcion, duracion)
SELECT l.evento_id,
       (SELECT id FROM empleados WHERE tipo_empleado = 'OPERADOR' ORDER BY id LIMIT 1),
       r.id, r.telefono, 'PERF_CARGA_20260812', l.numero % 600
FROM perf_llamadas l
JOIN perf_residentes r ON r.numero = ((l.numero - 1) % 20000) + 1;

-- 20.000 activaciones y sus eventos.
CREATE TEMP TABLE perf_activaciones (numero INTEGER, evento_id BIGINT) ON COMMIT DROP;
INSERT INTO perf_activaciones
SELECT gs, nextval('evento_id_seq') FROM generate_series(1, 20000) gs;
INSERT INTO eventos (id, momento)
SELECT evento_id, NOW() - (numero || ' seconds')::INTERVAL FROM perf_activaciones;
INSERT INTO alarmas_activas (id, alarma_id, estado_activacion, ultimo_disparo)
SELECT x.evento_id, a.id,
       (ARRAY['RECIBIDA','VERIFICANDO','CONFIRMADA','EN_CURSO','FALSA','RESUELTA'])[(x.numero % 6) + 1],
       NOW() - (x.numero || ' seconds')::INTERVAL
FROM perf_activaciones x
JOIN perf_alarmas a ON a.numero = ((x.numero - 1) % 500) + 1;

-- 20.000 incidencias vinculadas a las llamadas de prueba.
INSERT INTO incidencias (id, evento_id, zona_id, patrulla_id, tipo, prioridad, descripcion,
                         descripcion_zona, auto_asignada, momento_aceptacion_alerta, momento_llegada_lugar)
SELECT nextval('incidencia_id_seq'), l.evento_id, p.zona_id,
       CASE WHEN l.numero % 3 = 0 THEN NULL ELSE pp.id END,
       (ARRAY['ACCIDENTE','INUNDACION','SOLICITUD_ASISTENCIA','ALARMA_ACTIVA','OTRO'])[(l.numero % 5) + 1],
       (ARRAY['ALTA','MEDIA','BAJA'])[(l.numero % 3) + 1],
       'PERF_CARGA_20260812', 'aaaaaaaa', l.numero % 2 = 0,
       CASE WHEN l.numero % 3 <> 0 THEN NOW() ELSE NULL END,
       CASE WHEN l.numero % 4 = 0 THEN NOW() ELSE NULL END
FROM perf_llamadas l CROSS JOIN perf_ids p
JOIN perf_patrullas pp ON pp.numero = ((l.numero - 1) % 5000) + 1;

COMMIT;

SELECT 'urbanizaciones_perf', COUNT(*) FROM urbanizaciones WHERE nombre = 'PERF_CARGA_20260812'
UNION ALL SELECT 'residentes_perf', COUNT(*) FROM residentes WHERE nif LIKE 'PERF%'
UNION ALL SELECT 'alarmas_perf', COUNT(*) FROM alarmas a JOIN zonas z ON z.id=a.zona_id
    JOIN urbanizaciones u ON u.id=z.urbanizacion_id WHERE u.nombre='PERF_CARGA_20260812'
UNION ALL SELECT 'activaciones_perf', COUNT(*) FROM alarmas_activas aa JOIN alarmas a ON a.id=aa.alarma_id
    JOIN zonas z ON z.id=a.zona_id JOIN urbanizaciones u ON u.id=z.urbanizacion_id WHERE u.nombre='PERF_CARGA_20260812'
UNION ALL SELECT 'llamadas_perf', COUNT(*) FROM llamadas WHERE descripcion='PERF_CARGA_20260812'
UNION ALL SELECT 'incidencias_perf', COUNT(*) FROM incidencias WHERE descripcion='PERF_CARGA_20260812'
UNION ALL SELECT 'patrullas_perf', COUNT(*) FROM patrullas p JOIN urbanizaciones u ON u.id=p.urbanizacion_id
    WHERE u.nombre='PERF_CARGA_20260812';
