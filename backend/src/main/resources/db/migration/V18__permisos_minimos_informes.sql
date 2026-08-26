DO $$
BEGIN
  IF EXISTS (SELECT FROM pg_roles WHERE rolname='gessec_report') THEN
    GRANT SELECT ON incidencias,eventos,alarmas_activas,alarmas,zonas,zonas_comunes,
      urbanizaciones,turnos,patrullas,vehiculos,empleados,actualizaciones_kilometraje
      TO gessec_report;
    REVOKE ALL ON cuentas,residentes,llamadas,auditoria_acciones,peticiones_idempotentes
      FROM gessec_report;
  END IF;
END $$;
