-- Solo para bases desechables. Exige: SET app.allow_test_dataset = 'true';
DO $$ BEGIN
  IF current_setting('app.allow_test_dataset', true) IS DISTINCT FROM 'true' THEN
    RAISE EXCEPTION 'Dataset bloqueado: configure app.allow_test_dataset=true en una base de pruebas';
  END IF;
END $$;

-- Datos estables y mínimos; IDs altos para no colisionar con seeders normales.
INSERT INTO urbanizaciones (id, nombre)
VALUES (900001, 'Urbanización CI') ON CONFLICT (id) DO NOTHING;

SELECT setval('urbanizacion_id_seq', GREATEST((SELECT COALESCE(MAX(id), 1) FROM urbanizaciones), 1));
