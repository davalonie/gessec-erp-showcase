-- Hasta esta versión la JVM del backend funcionaba en Europe/Madrid mientras
-- Hibernate/JDBC lo hacía en UTC. java.sql.Time ancla TIME a una fecha de
-- invierno y terminaba persistiendo las horas civiles con una hora menos.
--
-- En instalaciones nuevas esta migración se ejecuta antes del seeder y no
-- modifica filas. Desde esta versión el backend completo se ejecuta en UTC y
-- Europe/Madrid se aplica únicamente al convertir instantes de negocio.
UPDATE turnos
SET hora_inicio = (hora_inicio + INTERVAL '1 hour')::time,
    hora_fin = (hora_fin + INTERVAL '1 hour')::time;
