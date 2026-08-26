from datetime import date, datetime, time

from app.db import fetch_all, fetch_one


def _start_datetime(desde: date) -> datetime:
    return datetime.combine(desde, time.min)


def _end_datetime_exclusive(hasta: date) -> datetime:
    """
    El usuario pasa hasta incluido.
    Internamente usamos menor que el día siguiente a las 00:00.
    """
    from datetime import timedelta
    return datetime.combine(hasta + timedelta(days=1), time.min)


def get_resumen(desde: date, hasta: date) -> dict:
    params = {
        "desde_dt": _start_datetime(desde),
        "hasta_dt": _end_datetime_exclusive(hasta),
        "desde_date": desde,
        "hasta_date": hasta,
    }

    resumen = fetch_one(
        """
        SELECT
          (SELECT COUNT(*) FROM incidencias i JOIN eventos e ON e.id=i.evento_id
           WHERE e.momento >= %(desde_dt)s AND e.momento < %(hasta_dt)s) incidencias_total,
          (SELECT COUNT(*) FROM incidencias i JOIN eventos e ON e.id=i.evento_id
           WHERE e.momento >= %(desde_dt)s AND e.momento < %(hasta_dt)s
             AND i.momento_llegada_lugar IS NOT NULL) incidencias_con_llegada,
          (SELECT COUNT(*) FROM incidencias i JOIN eventos e ON e.id=i.evento_id
           WHERE e.momento >= %(desde_dt)s AND e.momento < %(hasta_dt)s
             AND i.momento_llegada_lugar IS NULL) incidencias_sin_llegada,
          (SELECT COUNT(*) FROM incidencias i JOIN eventos e ON e.id=i.evento_id
           WHERE e.momento >= %(desde_dt)s AND e.momento < %(hasta_dt)s AND i.auto_asignada) auto_asignadas,
          (SELECT COUNT(*) FROM alarmas_activas aa
           WHERE aa.ultimo_disparo >= %(desde_dt)s AND aa.ultimo_disparo < %(hasta_dt)s) alarmas_total,
          (SELECT COUNT(*) FROM alarmas_activas aa
           WHERE aa.ultimo_disparo >= %(desde_dt)s AND aa.ultimo_disparo < %(hasta_dt)s
             AND aa.estado_activacion='RECIBIDA') alarmas_recibidas,
          (SELECT COUNT(*) FROM turnos t
           WHERE t.fecha_inicio BETWEEN %(desde_date)s AND %(hasta_date)s) turnos_total,
          (SELECT COALESCE(SUM(ak.kilometros),0) FROM actualizaciones_kilometraje ak
           WHERE ak.momento >= %(desde_dt)s AND ak.momento < %(hasta_dt)s) kilometros_total,
          (SELECT COUNT(*) FROM actualizaciones_kilometraje ak
           WHERE ak.momento >= %(desde_dt)s AND ak.momento < %(hasta_dt)s) kilometros_actualizaciones
        """,
        params,
    ) or {}

    return {
        "incidencias_total": int(resumen.get("incidencias_total") or 0),
        "incidencias_con_llegada": int(resumen.get("incidencias_con_llegada") or 0),
        "incidencias_sin_llegada": int(resumen.get("incidencias_sin_llegada") or 0),
        "incidencias_auto_asignadas": int(resumen.get("auto_asignadas") or 0),
        "alarmas_total": int(resumen.get("alarmas_total") or 0),
        "alarmas_recibidas": int(resumen.get("alarmas_recibidas") or 0),
        "alarmas_otros_estados": int(resumen.get("alarmas_total") or 0)
        - int(resumen.get("alarmas_recibidas") or 0),
        "turnos_total": int(resumen.get("turnos_total") or 0),
        "kilometros_total": int(resumen.get("kilometros_total") or 0),
        "kilometros_actualizaciones": int(resumen.get("kilometros_actualizaciones") or 0),
    }


def get_incidencias(desde: date, hasta: date) -> list[dict]:
    params = {
        "desde_dt": _start_datetime(desde),
        "hasta_dt": _end_datetime_exclusive(hasta),
    }

    return fetch_all(
        """
        SELECT
            i.id,
            e.momento,
            i.tipo,
            i.descripcion,
            i.descripcion_zona,
            i.auto_asignada,
            i.momento_aceptacion_alerta,
            i.momento_llegada_lugar,
            u.nombre AS urbanizacion,
            z.id AS zona_id,
            zc.descripcion AS zona_comun,
            i.patrulla_id
        FROM incidencias i
        LEFT JOIN eventos e ON e.id = i.evento_id
        LEFT JOIN zonas z ON z.id = i.zona_id
        LEFT JOIN zonas_comunes zc ON zc.id = z.id
        LEFT JOIN urbanizaciones u ON u.id = z.urbanizacion_id
        WHERE e.momento >= %(desde_dt)s
          AND e.momento < %(hasta_dt)s
        ORDER BY e.momento ASC, i.id ASC
        """,
        params,
    )


def get_alarmas_activas(desde: date, hasta: date) -> list[dict]:
    params = {
        "desde_dt": _start_datetime(desde),
        "hasta_dt": _end_datetime_exclusive(hasta),
    }

    return fetch_all(
        """
        SELECT
            aa.id,
            aa.estado_activacion,
            aa.ultimo_disparo,
            a.tipo_alarma,
            a.activa,
            a.activacion_manual,
            a.latitud,
            a.longitud,
            u.nombre AS urbanizacion,
            z.id AS zona_id,
            zc.descripcion AS zona_comun
        FROM alarmas_activas aa
        LEFT JOIN alarmas a ON a.id = aa.alarma_id
        LEFT JOIN zonas z ON z.id = a.zona_id
        LEFT JOIN zonas_comunes zc ON zc.id = z.id
        LEFT JOIN urbanizaciones u ON u.id = z.urbanizacion_id
        WHERE aa.ultimo_disparo >= %(desde_dt)s
          AND aa.ultimo_disparo < %(hasta_dt)s
        ORDER BY aa.ultimo_disparo ASC, aa.id ASC
        """,
        params,
    )


def get_turnos(desde: date, hasta: date) -> list[dict]:
    params = {
        "desde_date": desde,
        "hasta_date": hasta,
    }

    return fetch_all(
        """
        SELECT
            t.id,
            t.fecha_inicio,
            t.hora_inicio,
            t.hora_fin,
            t.tipo_de_turno,
            p.id AS patrulla_id,
            u.nombre AS urbanizacion,
            v.matricula,
            v.marca,
            v.modelo,
            jefe.nombre AS jefe_nombre,
            jefe.apellidos AS jefe_apellidos
        FROM turnos t
        LEFT JOIN patrullas p ON p.turno_id = t.id
        LEFT JOIN urbanizaciones u ON u.id = p.urbanizacion_id
        LEFT JOIN vehiculos v ON v.id = p.vehiculo_id
        LEFT JOIN empleados jefe ON jefe.id = p.vigilante_jefe_id
        WHERE t.fecha_inicio >= %(desde_date)s
          AND t.fecha_inicio <= %(hasta_date)s
        ORDER BY t.fecha_inicio ASC, t.hora_inicio ASC, t.id ASC
        """,
        params,
    )


def get_kilometraje(desde: date, hasta: date) -> list[dict]:
    params = {
        "desde_dt": _start_datetime(desde),
        "hasta_dt": _end_datetime_exclusive(hasta),
    }

    return fetch_all(
        """
        SELECT
            ak.id,
            ak.momento,
            ak.kilometros,
            ak.incidencia,
            t.id AS turno_id,
            t.fecha_inicio,
            p.id AS patrulla_id,
            v.matricula,
            v.marca,
            v.modelo
        FROM actualizaciones_kilometraje ak
        LEFT JOIN turnos t ON t.id = ak.turno_id
        LEFT JOIN patrullas p ON p.turno_id = t.id
        LEFT JOIN vehiculos v ON v.id = p.vehiculo_id
        WHERE ak.momento >= %(desde_dt)s
          AND ak.momento < %(hasta_dt)s
        ORDER BY ak.momento ASC, ak.id ASC
        """,
        params,
    )
