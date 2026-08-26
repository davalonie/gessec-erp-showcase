-- La inserción JOINED crea primero `zonas` y después su tabla hija. Por eso la
-- comprobación debe diferirse hasta el final de la transacción.
CREATE OR REPLACE FUNCTION comprobar_subtipo_zona() RETURNS trigger AS $$
DECLARE
  zona_id bigint := COALESCE(NEW.id, OLD.id);
  esperado varchar(12);
  residencias_count integer;
  comunes_count integer;
BEGIN
  SELECT tipo_zona INTO esperado FROM zonas WHERE id = zona_id;
  IF NOT FOUND THEN
    RETURN NULL; -- se está eliminando el agregado completo
  END IF;

  SELECT count(*) INTO residencias_count FROM residencias WHERE id = zona_id;
  SELECT count(*) INTO comunes_count FROM zonas_comunes WHERE id = zona_id;
  IF residencias_count + comunes_count <> 1
     OR (esperado = 'RESIDENCIA' AND residencias_count <> 1)
     OR (esperado = 'COMUN' AND comunes_count <> 1) THEN
    RAISE EXCEPTION 'La zona % no tiene exactamente el subtipo indicado por %', zona_id, esperado;
  END IF;
  RETURN NULL;
END;
$$ LANGUAGE plpgsql;

CREATE CONSTRAINT TRIGGER zonas_subtipo_integridad
AFTER INSERT OR UPDATE OR DELETE ON zonas
DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION comprobar_subtipo_zona();
CREATE CONSTRAINT TRIGGER residencias_subtipo_integridad
AFTER INSERT OR UPDATE OR DELETE ON residencias
DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION comprobar_subtipo_zona();
CREATE CONSTRAINT TRIGGER zonas_comunes_subtipo_integridad
AFTER INSERT OR UPDATE OR DELETE ON zonas_comunes
DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION comprobar_subtipo_zona();
