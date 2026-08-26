-- Los maestros operativos conservan las relaciones históricas. `en_alta` no
-- sustituye estados de negocio como alarmas.activa o el estado de una patrulla.
ALTER TABLE residentes ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE residentes ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE residentes ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE residentes ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE empleados ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE empleados ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE empleados ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE empleados ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE vehiculos ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE vehiculos ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE vehiculos ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE vehiculos ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE urbanizaciones ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE urbanizaciones ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE urbanizaciones ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE urbanizaciones ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE alarmas ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE alarmas ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE alarmas ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE alarmas ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE patrullas ADD COLUMN en_alta BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE patrullas ADD COLUMN fecha_baja TIMESTAMPTZ;
ALTER TABLE patrullas ADD COLUMN motivo_baja VARCHAR(500);
ALTER TABLE patrullas ADD COLUMN autor_baja VARCHAR(100);

ALTER TABLE residentes ADD CONSTRAINT residentes_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));
ALTER TABLE empleados ADD CONSTRAINT empleados_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));
ALTER TABLE vehiculos ADD CONSTRAINT vehiculos_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));
ALTER TABLE urbanizaciones ADD CONSTRAINT urbanizaciones_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));
ALTER TABLE alarmas ADD CONSTRAINT alarmas_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));
ALTER TABLE patrullas ADD CONSTRAINT patrullas_baja_coherente CHECK
  ((en_alta AND fecha_baja IS NULL AND motivo_baja IS NULL AND autor_baja IS NULL)
   OR (NOT en_alta AND fecha_baja IS NOT NULL AND motivo_baja IS NOT NULL AND autor_baja IS NOT NULL));

CREATE INDEX idx_residentes_en_alta ON residentes (en_alta);
CREATE INDEX idx_empleados_en_alta ON empleados (en_alta);
CREATE INDEX idx_vehiculos_en_alta ON vehiculos (en_alta);
CREATE INDEX idx_urbanizaciones_en_alta ON urbanizaciones (en_alta);
CREATE INDEX idx_alarmas_en_alta ON alarmas (en_alta);
CREATE INDEX idx_patrullas_en_alta ON patrullas (en_alta);
