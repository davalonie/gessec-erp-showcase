\set ON_ERROR_STOP on

BEGIN;
SELECT pg_advisory_xact_lock(20260812);

-- Conservamos exclusivamente la cuenta admin y, si la tiene, su empleado asociado.
CREATE TEMP TABLE admin_guardado ON COMMIT DROP AS
SELECT c.id cuenta_id, c.username, c.password, c.activa, c.cambiar_contraseña,
       c.authority, c.tokens_validos_desde, c.empleado_id
FROM cuentas c WHERE c.username = 'admin';

DO $$
BEGIN
    IF (SELECT COUNT(*) FROM admin_guardado) <> 1 THEN
        RAISE EXCEPTION 'Debe existir exactamente una cuenta admin antes de cargar datos';
    END IF;
END $$;

DELETE FROM actualizaciones_kilometraje;
DELETE FROM incidencias;
DELETE FROM alarmas_activas;
DELETE FROM llamadas;
DELETE FROM eventos;
DELETE FROM patrulla_vigilantes;
DELETE FROM patrullas;
DELETE FROM turnos;
DELETE FROM alarmas;
DELETE FROM residentes;
DELETE FROM habilitaciones;
DELETE FROM disponibilidad;
DELETE FROM contratos;
DELETE FROM zonas_comunes;
DELETE FROM residencias;
DELETE FROM zonas;
DELETE FROM vehiculos;
DELETE FROM cuentas WHERE username <> 'admin';
DELETE FROM empleados
WHERE id <> ALL (SELECT empleado_id FROM admin_guardado WHERE empleado_id IS NOT NULL);
DELETE FROM urbanizaciones;

-- Reinicio de secuencias respetando el posible empleado/cuenta del administrador.
SELECT setval('urbanizacion_id_seq', 1, false);
SELECT setval('zona_id_seq', 1, false);
SELECT setval('residente_id_seq', 1, false);
SELECT setval('vehiculo_id_seq', 1, false);
SELECT setval('turno_id_seq', 1, false);
SELECT setval('patrulla_id_seq', 1, false);
SELECT setval('alarma_id_seq', 1, false);
SELECT setval('evento_id_seq', 1, false);
SELECT setval('incidencia_id_seq', 1, false);
SELECT setval('contrato_id_seq', 1, false);
SELECT setval('disponibilidad_id_seq', 1, false);
SELECT setval('habilitacion_id_seq', 1, false);
SELECT setval('actualizacion_kilometraje_id_seq', 1, false);
SELECT setval('empleado_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM empleados), 0), 1),
              EXISTS (SELECT 1 FROM empleados));
SELECT setval('cuenta_id_seq', GREATEST(COALESCE((SELECT MAX(id) FROM cuentas), 0), 1),
              EXISTS (SELECT 1 FROM cuentas));

-- 30 urbanizaciones: 27 con contrato activo, dos con contrato vencido y una sin contrato.
INSERT INTO urbanizaciones (id, nombre)
SELECT nextval('urbanizacion_id_seq'),
       (ARRAY['Los Almendros','Mirador del Norte','Jardines del Río','Las Encinas','Monteverde',
              'Puerta del Sol','Valle Azul','Los Olivos','La Dehesa','Pinar Alto',
              'Residencial Europa','Vega Serena','Parque del Este','La Atalaya','Ribera Verde',
              'Los Robles','Sierra Clara','El Retiro','Campo Real','Las Terrazas',
              'Costa Jardín','Prado Nuevo','Villa Serena','Los Sauces','Altos del Lago',
              'Fuente Dorada','El Mirador','Residencial Centro','Lomas del Sur','Camino Real'])[gs]
FROM generate_series(1, 30) gs;

INSERT INTO contratos (id, num_min_patrullas_semanales, tiempo_respuesta,
                       penalizacion_economica, fecha_contratacion, fecha_fin, urbanizacion_id)
SELECT nextval('contrato_id_seq'), 7 + (u.id % 15), 8 + (u.id % 13),
       900 + (u.id % 8) * 275, CURRENT_DATE - (180 + u.id)::int,
       CASE WHEN u.id <= 27 THEN CURRENT_DATE + (180 + u.id * 7)::int
            ELSE CURRENT_DATE - (u.id - 27)::int * 30 END,
       u.id
FROM urbanizaciones u WHERE u.id <= 29;

-- 200 residencias y 4 zonas comunes por urbanización.
INSERT INTO zonas (id, urbanizacion_id)
SELECT nextval('zona_id_seq'), u.id FROM urbanizaciones u CROSS JOIN generate_series(1, 204);

WITH numeradas AS (
    SELECT z.id, z.urbanizacion_id,
           row_number() OVER (PARTITION BY z.urbanizacion_id ORDER BY z.id) numero
    FROM zonas z
)
INSERT INTO residencias (id, direccion)
SELECT id,
       (ARRAY['Calle Mayor','Avenida del Parque','Paseo de los Olmos','Calle Real',
              'Camino del Prado','Ronda Norte','Calle de la Fuente','Paseo del Lago'])[((numero - 1) % 8) + 1]
       || ' ' || numero
FROM numeradas WHERE numero <= 200;

WITH numeradas AS (
    SELECT z.id, row_number() OVER (PARTITION BY z.urbanizacion_id ORDER BY z.id) numero
    FROM zonas z
)
INSERT INTO zonas_comunes (id, descripcion)
SELECT id, (ARRAY['Acceso principal','Garaje comunitario','Piscina y zona deportiva','Parque comunitario'])[numero - 200]
FROM numeradas WHERE numero BETWEEN 201 AND 204;

-- 15.000 residentes distribuidos de forma uniforme.
CREATE TEMP TABLE residencias_ids (numero int, id bigint) ON COMMIT DROP;
INSERT INTO residencias_ids
SELECT row_number() OVER (ORDER BY id)::int, id FROM residencias;
INSERT INTO residentes (id, nif, nombre, apellidos, telefono, residencia_id)
SELECT nextval('residente_id_seq'),
       lpad(gs::text, 8, '0') || chr(65 + (gs % 23)),
       (ARRAY['Lucía','Carlos','Marta','David','Elena','Javier','Laura','Miguel','Sara','Pablo',
              'Carmen','Sergio','Ana','Raúl','Patricia','Diego','Isabel','Álvaro','Nuria','Marcos'])[(gs % 20) + 1],
       (ARRAY['García López','Martín Ruiz','Sánchez Pérez','Fernández Díaz','Moreno Gómez',
              'Romero Navarro','Torres Jiménez','Vega Castillo','Ortega Santos','Molina Ramos'])[(gs % 10) + 1],
       '6' || lpad((10000000 + gs)::text, 8, '0'),
       ri.id
FROM generate_series(1, 15000) gs
JOIN residencias_ids ri ON ri.numero = ((gs - 1) % 6000) + 1;

-- 240 empleados nuevos: 200 vigilantes, 24 operadores, 10 jefes y 6 RRHH.
CREATE TEMP TABLE empleados_nuevos (numero int, id bigint, tipo text) ON COMMIT DROP;
INSERT INTO empleados_nuevos
SELECT gs, nextval('empleado_id_seq'),
       CASE WHEN gs <= 200 THEN 'VIGILANTE' WHEN gs <= 224 THEN 'OPERADOR'
            WHEN gs <= 234 THEN 'JEFE_DE_SEGURIDAD' ELSE 'RRHH' END
FROM generate_series(1, 240) gs;

INSERT INTO empleados (id, nif, nombre, apellidos, telefono, domicilio, fecha_alta_empresa, tipo_empleado)
SELECT id, 'E' || lpad(numero::text, 8, '0'),
       (ARRAY['Alejandro','Andrea','Antonio','Beatriz','Daniel','Eva','Fernando','Gloria','Hugo','Irene',
              'Jorge','Lorena','Manuel','Noelia','Óscar','Paula','Rubén','Silvia','Víctor','Alicia'])[(numero % 20) + 1],
       (ARRAY['Alonso García','Blanco Martín','Crespo Ruiz','Delgado Pérez','Esteban Sanz',
              'Ferrer Vega','Gil Romero','Herrera Díaz','Iglesias Mora','Jiménez León'])[(numero % 10) + 1],
       '7' || lpad((20000000 + numero)::text, 8, '0'),
       'Calle del Trabajo ' || numero, CURRENT_DATE - (120 + numero % 1800), tipo
FROM empleados_nuevos;

-- Cuentas adicionales; reutilizan el hash de admin, por tanto la contraseña es 12341234.
INSERT INTO cuentas (id, username, password, activa, cambiar_contraseña, authority,
                     empleado_id, tokens_validos_desde)
SELECT nextval('cuenta_id_seq'),
       CASE e.tipo WHEN 'OPERADOR' THEN 'operador' WHEN 'JEFE_DE_SEGURIDAD' THEN 'jefe'
                   WHEN 'RRHH' THEN 'rrhh' ELSE 'vigilante' END || e.numero,
       a.password, true, false,
       CASE e.tipo WHEN 'OPERADOR' THEN 'ROLE_OPERADOR' WHEN 'JEFE_DE_SEGURIDAD' THEN 'ROLE_JEFE_SEGURIDAD'
                   WHEN 'RRHH' THEN 'ROLE_RRHH' ELSE 'ROLE_VIGILANTE' END,
       e.id, TIMESTAMPTZ '1970-01-01 00:00:00+00'
FROM empleados_nuevos e CROSS JOIN admin_guardado a
WHERE e.numero > 200 OR e.numero % 10 = 0;

-- Habilitaciones: vigentes, caducadas y alertas de caducidad dentro de 30 días.
INSERT INTO habilitaciones (id, fecha_obtencion, fecha_caducidad, categoria_profesional, empleado_id)
SELECT nextval('habilitacion_id_seq'), CURRENT_DATE - (500 + numero % 700),
       CASE WHEN numero > 180 AND numero % 4 = 0 THEN CURRENT_DATE - (numero % 90 + 1)
            WHEN numero % 15 = 0 THEN CURRENT_DATE + (numero % 29 + 1)
            ELSE CURRENT_DATE + (365 + numero % 900) END,
       CASE WHEN tipo = 'JEFE_DE_SEGURIDAD' THEN 'Jefe de seguridad' ELSE 'Vigilante de seguridad' END,
       id
FROM empleados_nuevos WHERE tipo IN ('VIGILANTE','JEFE_DE_SEGURIDAD');

INSERT INTO habilitaciones (id, fecha_obtencion, fecha_caducidad, categoria_profesional, empleado_id)
SELECT nextval('habilitacion_id_seq'), CURRENT_DATE - 900,
       CASE WHEN numero % 3 = 0 THEN CURRENT_DATE - 60 ELSE CURRENT_DATE + 730 END,
       'Escolta privado', id
FROM empleados_nuevos WHERE tipo = 'VIGILANTE' AND numero % 4 = 0;

-- Historial y ausencias actuales/futuras. Los empleados ausentes no se usan en patrullas próximas.
INSERT INTO disponibilidad (id, tipo_disponibilidad, fecha_inicio, fecha_fin, aprobada, empleado_id)
SELECT nextval('disponibilidad_id_seq'), 'VACACIONES', CURRENT_DATE - 45, CURRENT_DATE - 31, true, id
FROM empleados_nuevos WHERE tipo = 'VIGILANTE' AND numero BETWEEN 151 AND 180 AND numero % 3 = 0;
INSERT INTO disponibilidad (id, tipo_disponibilidad, fecha_inicio, fecha_fin, aprobada, empleado_id)
SELECT nextval('disponibilidad_id_seq'),
       CASE WHEN numero % 3 = 0 THEN 'BAJA_MEDICA' WHEN numero % 3 = 1 THEN 'VACACIONES' ELSE 'PERMISO' END,
       CURRENT_DATE - 2, CURRENT_DATE + 10, true, id
FROM empleados_nuevos WHERE tipo = 'VIGILANTE' AND numero BETWEEN 181 AND 195;
INSERT INTO disponibilidad (id, tipo_disponibilidad, fecha_inicio, fecha_fin, aprobada, empleado_id)
SELECT nextval('disponibilidad_id_seq'), 'VACACIONES', CURRENT_DATE + 20, CURRENT_DATE + 34, true, id
FROM empleados_nuevos WHERE tipo = 'VIGILANTE' AND numero BETWEEN 160 AND 170;

-- Flota suficientemente grande para no repetir vehículo dentro de una franja.
INSERT INTO vehiculos (id, matricula, fecha_matriculacion, marca, modelo, detalles)
SELECT nextval('vehiculo_id_seq'), lpad((1000 + gs)::text, 4, '0') || chr(65 + gs % 20) || chr(65 + gs % 19) || chr(65 + gs % 18),
       CURRENT_DATE - (400 + gs * 13),
       (ARRAY['Toyota','Dacia','Seat','Hyundai','Ford','Renault','Nissan','Kia','Skoda','Peugeot'])[(gs % 10) + 1],
       (ARRAY['RAV4','Duster','Ateca','Tucson','Kuga','Austral','Qashqai','Sportage','Karoq','3008'])[(gs % 10) + 1],
       CASE WHEN gs % 17 = 0 THEN 'Revisión programada el próximo mes' ELSE NULL END
FROM generate_series(1, 100) gs;

-- 30 patrullas diarias desde hace 62 días hasta dentro de 7 días.
-- Cada patrulla usa tres empleados; los 90 utilizados en un día son distintos.
CREATE TEMP TABLE plan_patrullas (numero int, fecha date, franja int, ordinal int,
                                  turno_id bigint, patrulla_id bigint) ON COMMIT DROP;
INSERT INTO plan_patrullas
SELECT row_number() OVER ()::int, fecha, ((p - 1) % 4)::int, p,
       nextval('turno_id_seq'), nextval('patrulla_id_seq')
FROM generate_series(CURRENT_DATE - 62, CURRENT_DATE + 7, interval '1 day') fecha
CROSS JOIN generate_series(1, 30) p;

INSERT INTO turnos (id, fecha_inicio, hora_inicio, hora_fin, tipo_de_turno, cantidad_actualizaciones_km)
SELECT turno_id, fecha,
       (ARRAY[TIME '00:00',TIME '06:00',TIME '14:00',TIME '22:00'])[franja + 1],
       (ARRAY[TIME '06:00',TIME '14:00',TIME '22:00',TIME '23:59'])[franja + 1],
       (ARRAY['MADRUGADA','MANANA','TARDE','NOCHE'])[franja + 1],
       CASE WHEN fecha <= CURRENT_DATE THEN 1 ELSE 0 END
FROM plan_patrullas;

INSERT INTO patrullas (id, vehiculo_id, turno_id, urbanizacion_id, vigilante_jefe_id, latitud, longitud)
SELECT p.patrulla_id,
       1 + ((p.ordinal - 1 + p.franja * 25) % 100), p.turno_id,
       1 + ((p.ordinal + extract(day from p.fecha)::int) % 27),
       e.id, 40.40 + (p.ordinal % 20) * 0.004, -3.75 + (p.ordinal % 25) * 0.004
FROM plan_patrullas p
JOIN empleados_nuevos e ON e.numero = 1 + ((p.ordinal - 1) * 3 + extract(doy from p.fecha)::int * 97) % 150;

INSERT INTO patrulla_vigilantes (patrulla_id, vigilante_id)
SELECT p.patrulla_id, e.id
FROM plan_patrullas p CROSS JOIN generate_series(1, 2) puesto
JOIN empleados_nuevos e ON e.numero = 1 + ((p.ordinal - 1) * 3 + puesto + extract(doy from p.fecha)::int * 97) % 150;

INSERT INTO actualizaciones_kilometraje (id, turno_id, kilometros, momento, incidencia)
SELECT nextval('actualizacion_kilometraje_id_seq'), turno_id, 8 + (numero % 95),
       fecha + (ARRAY[TIME '03:00',TIME '10:00',TIME '18:00',TIME '23:00'])[franja + 1],
       numero % 37 = 0
FROM plan_patrullas WHERE fecha BETWEEN CURRENT_DATE - 62 AND CURRENT_DATE;

-- 1.800 alarmas (aprox. una por cada 3,3 residencias).
INSERT INTO alarmas (id, zona_id, tipo_alarma, activacion_manual, activa, latitud, longitud)
SELECT nextval('alarma_id_seq'), 1 + ((gs * 37) % 6000),
       (ARRAY['INTRUSION','HUMO','SENSOR','PANICO','ASISTENCIA_MEDICA','INCENDIO','CAIDA','INACTIVIDAD'])[(gs % 8) + 1],
       gs % 9 = 0, gs % 25 <> 0,
       40.38 + (gs % 80) * 0.0012, -3.78 + (gs % 90) * 0.0011
FROM generate_series(1, 1800) gs;

-- 12.000 llamadas durante los últimos dos meses, con mayor densidad en días recientes.
CREATE TEMP TABLE llamadas_generadas (numero int, evento_id bigint, momento timestamp) ON COMMIT DROP;
INSERT INTO llamadas_generadas
SELECT gs, nextval('evento_id_seq'),
       CURRENT_TIMESTAMP - ((gs * 431) % 5356800) * interval '1 second'
FROM generate_series(1, 12000) gs;
INSERT INTO eventos (id, momento) SELECT evento_id, momento FROM llamadas_generadas;
INSERT INTO llamadas (id, operador_id, residente_id, telefono, descripcion, duracion)
SELECT l.evento_id, e.id, r.id, r.telefono,
       (ARRAY['Consulta de acceso','Aviso por ruido','Solicitud de asistencia','Comunicación de avería',
              'Información al residente','Aviso de vehículo desconocido'])[(l.numero % 6) + 1],
       25 + (l.numero * 17 % 540)
FROM llamadas_generadas l
JOIN residentes r ON r.id = 1 + ((l.numero * 29) % 15000)
JOIN empleados_nuevos e ON e.numero = 201 + (l.numero % 24);

-- 6.000 activaciones: unas 3,3 por alarma en dos meses.
CREATE TEMP TABLE activaciones_generadas (numero int, evento_id bigint, alarma_id bigint,
                                          momento timestamp, estado text) ON COMMIT DROP;
INSERT INTO activaciones_generadas
SELECT gs, nextval('evento_id_seq'), 1 + ((gs * 31) % 1800),
       CURRENT_TIMESTAMP - ((gs * 887) % 5356800) * interval '1 second',
       CASE WHEN gs <= 8 THEN (ARRAY['RECIBIDA','VERIFICANDO','CONFIRMADA','EN_CURSO'])[((gs - 1) % 4) + 1]
            WHEN gs % 5 = 0 THEN 'FALSA' ELSE 'RESUELTA' END
FROM generate_series(1, 6000) gs;
INSERT INTO eventos (id, momento) SELECT evento_id, momento FROM activaciones_generadas;
INSERT INTO alarmas_activas (id, alarma_id, estado_activacion, ultimo_disparo)
SELECT evento_id, alarma_id, estado, momento + (numero % 8) * interval '1 minute'
FROM activaciones_generadas;

-- 5.000 incidencias: 3.200 proceden de llamadas y 1.800 de activaciones.
CREATE TEMP TABLE incidencias_fuente (numero int, evento_id bigint, zona_id bigint,
                                     momento timestamp, origen_alarma boolean) ON COMMIT DROP;
INSERT INTO incidencias_fuente
SELECT row_number() OVER ()::int, evento_id, 1 + ((numero * 43) % 6000), momento, false
FROM llamadas_generadas WHERE numero <= 3200;
INSERT INTO incidencias_fuente
SELECT 3200 + row_number() OVER ()::int, a.evento_id, al.zona_id, a.momento, true
FROM activaciones_generadas a JOIN alarmas al ON al.id = a.alarma_id
WHERE a.numero BETWEEN 9 AND 1808;

INSERT INTO incidencias (id, evento_id, zona_id, patrulla_id, tipo, prioridad, descripcion,
                         descripcion_zona, auto_asignada, momento_aceptacion_alerta, momento_llegada_lugar)
SELECT nextval('incidencia_id_seq'), f.evento_id, f.zona_id,
       CASE WHEN f.numero % 6 = 0 THEN NULL ELSE p.patrulla_id END,
       CASE WHEN f.origen_alarma THEN 'ALARMA_ACTIVA'
            ELSE (ARRAY['SOLICITUD_ASISTENCIA','ACCIDENTE','INUNDACION','OTRO'])[(f.numero % 4) + 1] END,
       (ARRAY['MEDIA','BAJA','MEDIA','ALTA'])[(f.numero % 4) + 1],
       CASE WHEN f.origen_alarma THEN 'Incidencia generada por una activación confirmada'
            ELSE 'Incidencia comunicada durante una llamada de un residente' END,
       COALESCE(r.direccion, zc.descripcion), f.numero % 3 = 0,
       f.momento + (1 + f.numero % 8) * interval '1 minute',
       CASE WHEN f.numero <= 4975 THEN f.momento + (8 + f.numero % 45) * interval '1 minute' ELSE NULL END
FROM incidencias_fuente f
LEFT JOIN residencias r ON r.id = f.zona_id
LEFT JOIN zonas_comunes zc ON zc.id = f.zona_id
LEFT JOIN LATERAL (
    SELECT pp.patrulla_id FROM plan_patrullas pp
    WHERE pp.fecha = f.momento::date
    ORDER BY abs(pp.ordinal - (f.numero % 30)) LIMIT 1
) p ON true;

-- Las activaciones vinculadas a incidencias resueltas deben quedar resueltas.
UPDATE alarmas_activas aa SET estado_activacion = 'RESUELTA'
FROM incidencias i
WHERE i.evento_id = aa.id AND i.momento_llegada_lugar IS NOT NULL;

-- Validaciones de coherencia: cualquier incumplimiento revierte toda la transacción.
DO $$
DECLARE errores int;
BEGIN
    SELECT COUNT(*) INTO errores FROM (
        SELECT t.fecha_inicio, p.vehiculo_id, t.hora_inicio, COUNT(*)
        FROM patrullas p JOIN turnos t ON t.id = p.turno_id
        GROUP BY t.fecha_inicio, p.vehiculo_id, t.hora_inicio HAVING COUNT(*) > 1
    ) x;
    IF errores > 0 THEN RAISE EXCEPTION 'Vehículos duplicados en el mismo turno: %', errores; END IF;

    SELECT COUNT(*) INTO errores FROM (
        SELECT fecha, empleado_id, COUNT(*) FROM (
            SELECT t.fecha_inicio fecha, p.vigilante_jefe_id empleado_id
            FROM patrullas p JOIN turnos t ON t.id=p.turno_id
            UNION ALL
            SELECT t.fecha_inicio, pv.vigilante_id FROM patrulla_vigilantes pv
            JOIN patrullas p ON p.id=pv.patrulla_id JOIN turnos t ON t.id=p.turno_id
        ) asignaciones GROUP BY fecha, empleado_id HAVING COUNT(*) > 1
    ) x;
    IF errores > 0 THEN RAISE EXCEPTION 'Empleados con más de un turno diario: %', errores; END IF;

    IF EXISTS (SELECT 1 FROM incidencias i LEFT JOIN eventos e ON e.id=i.evento_id WHERE e.id IS NULL) THEN
        RAISE EXCEPTION 'Existen incidencias sin evento';
    END IF;
    IF EXISTS (SELECT 1 FROM incidencias WHERE momento_llegada_lugar IS NOT NULL
               AND momento_aceptacion_alerta > momento_llegada_lugar) THEN
        RAISE EXCEPTION 'Existen incidencias con cronología inválida';
    END IF;
    IF EXISTS (
        SELECT 1 FROM (
            SELECT t.fecha_inicio fecha, p.vigilante_jefe_id empleado_id
            FROM patrullas p JOIN turnos t ON t.id=p.turno_id
            UNION ALL
            SELECT t.fecha_inicio, pv.vigilante_id FROM patrulla_vigilantes pv
            JOIN patrullas p ON p.id=pv.patrulla_id JOIN turnos t ON t.id=p.turno_id
        ) a JOIN disponibilidad d ON d.empleado_id=a.empleado_id AND d.aprobada
        WHERE a.fecha BETWEEN d.fecha_inicio AND COALESCE(d.fecha_fin, DATE '9999-12-31')
    ) THEN
        RAISE EXCEPTION 'Hay empleados de patrulla no disponibles';
    END IF;
END $$;

COMMIT;

SELECT 'urbanizaciones' entidad, COUNT(*) total FROM urbanizaciones
UNION ALL SELECT 'residencias', COUNT(*) FROM residencias
UNION ALL SELECT 'residentes', COUNT(*) FROM residentes
UNION ALL SELECT 'empleados', COUNT(*) FROM empleados
UNION ALL SELECT 'cuentas', COUNT(*) FROM cuentas
UNION ALL SELECT 'vehiculos', COUNT(*) FROM vehiculos
UNION ALL SELECT 'patrullas', COUNT(*) FROM patrullas
UNION ALL SELECT 'alarmas', COUNT(*) FROM alarmas
UNION ALL SELECT 'activaciones', COUNT(*) FROM alarmas_activas
UNION ALL SELECT 'llamadas', COUNT(*) FROM llamadas
UNION ALL SELECT 'incidencias', COUNT(*) FROM incidencias
ORDER BY entidad;
