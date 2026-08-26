-- Las incidencias rápidas pueden ser registradas por una cuenta administrativa
-- sin empleado asociado. No se atribuye la llamada a un operador inexistente.
ALTER TABLE llamadas ALTER COLUMN operador_id DROP NOT NULL;
