-- Validación deliberadamente no idempotente: falla si una instalación adoptada
-- tiene objetos homónimos pero con una definición distinta a la esperada.
DO $$
BEGIN
  IF (SELECT data_type FROM information_schema.columns
      WHERE table_schema='public' AND table_name='incidencias' AND column_name='momento_resolucion')
      <> 'timestamp with time zone' THEN
    RAISE EXCEPTION 'Deriva: incidencias.momento_resolucion no es timestamptz';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_indexes WHERE schemaname='public'
      AND indexname='ux_incidencias_evento') THEN
    RAISE EXCEPTION 'Deriva: falta unicidad de incidencia por evento';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname='contratos_vigencia_no_solapada'
      AND contype='x') THEN
    RAISE EXCEPTION 'Deriva: falta exclusión de contratos solapados';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname='zonas_subtipo_integridad'
      AND NOT tgisinternal) THEN
    RAISE EXCEPTION 'Deriva: falta integridad diferida de subtipos de zona';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints
      WHERE table_schema='public' AND table_name='patrulla_vigilantes'
      AND constraint_type IN ('PRIMARY KEY','UNIQUE')) THEN
    RAISE EXCEPTION 'Deriva: patrulla_vigilantes no tiene unicidad';
  END IF;
END $$;
