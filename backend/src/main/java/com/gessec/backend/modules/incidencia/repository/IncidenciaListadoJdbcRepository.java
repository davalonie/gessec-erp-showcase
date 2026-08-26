package com.gessec.backend.modules.incidencia.repository;

import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.evento.dto.EventoDto;
import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.modules.incidencia.domain.EstadoIncidencia;
import com.gessec.backend.modules.incidencia.domain.OrigenResolucion;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.shared.dto.PatrullaReferenciaDto;
import com.gessec.backend.shared.dto.UrbanizacionReferenciaDto;
import com.gessec.backend.shared.dto.ZonaReferenciaDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Types;
import java.util.List;

@Repository
public class IncidenciaListadoJdbcRepository {

    private static final String FROM = """
            FROM incidencias i
            JOIN eventos e ON e.id = i.evento_id
            JOIN zonas z ON z.id = i.zona_id
            JOIN urbanizaciones u ON u.id = z.urbanizacion_id
            LEFT JOIN residencias rz ON rz.id = z.id
            LEFT JOIN zonas_comunes zc ON zc.id = z.id
            LEFT JOIN llamadas l ON l.id = e.id
            LEFT JOIN residentes r ON r.id = l.residente_id
            LEFT JOIN alarmas_activas aa ON aa.id = e.id
            LEFT JOIN alarmas a ON a.id = aa.alarma_id
            LEFT JOIN cuentas c ON c.id = i.resuelta_por_cuenta_id
            LEFT JOIN LATERAL (
                SELECT co.tiempo_respuesta FROM contratos co
                WHERE co.urbanizacion_id = u.id
                  AND e.momento::date BETWEEN co.fecha_contratacion AND co.fecha_fin
                ORDER BY co.fecha_contratacion DESC, co.id DESC LIMIT 1
            ) contrato_evento ON TRUE
            """;

    private final NamedParameterJdbcTemplate jdbc;

    public IncidenciaListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<IncidenciaDto> buscar(String busqueda, Long idExacto, String estado, TipoPrioridad prioridad, TipoIncidencia tipo,
                            TipoIncidencia tipoBusqueda, int pagina, int tamano) {
        Filtro filtro = filtro(busqueda, idExacto, estado, prioridad, tipo, tipoBusqueda);
        Long idBusqueda = com.gessec.backend.shared.jdbc.BusquedaRelevante.parsearId(busqueda);
        MapSqlParameterSource params = filtro.params()
                .addValue("idBusqueda", idBusqueda, Types.BIGINT)
                .addValue("limite", tamano).addValue("offset", pagina * tamano);
        String select = """
                SELECT i.id, i.evento_id, e.momento, i.zona_id, u.id AS urbanizacion_id,
                       u.nombre AS urbanizacion, rz.direccion, zc.descripcion AS zona_comun,
                       i.patrulla_id, i.tipo, i.prioridad, i.descripcion, i.descripcion_zona,
                       i.auto_asignada, i.momento_aceptacion_alerta, i.momento_llegada_lugar,
                       i.estado, i.momento_resolucion, i.informe_resolucion,
                       i.origen_resolucion, c.username AS resuelta_por,
                       contrato_evento.tiempo_respuesta AS objetivo_respuesta,
                       l.id AS llamada_id, l.telefono, l.notificante AS llamada_notificante, r.nombre AS residente_nombre,
                       r.apellidos AS residente_apellidos, aa.id AS activacion_id, a.tipo_alarma,
                       COUNT(*) OVER() AS total
                """;
        String orden = com.gessec.backend.shared.jdbc.BusquedaRelevante.ordenarPorId(
                "i", "i.id ASC", idExacto == null && busqueda != null && !busqueda.isBlank());
        List<Fila> filas = jdbc.query(select + FROM + filtro.sql()
                + orden + " LIMIT :limite OFFSET :offset", params,
                (rs, n) -> new Fila(mapear(rs, n), rs.getLong("total")));
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::incidencia).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    private IncidenciaDto mapear(ResultSet rs, int fila) throws SQLException {
        IncidenciaDto dto = new IncidenciaDto();
        dto.setId(rs.getLong("id"));
        dto.setEvento(evento(rs));
        dto.setZona(zona(rs));
        Long patrullaId = rs.getObject("patrulla_id", Long.class);
        if (patrullaId != null) {
            dto.setPatrulla(new PatrullaReferenciaDto(patrullaId));
        }
        dto.setTipo(TipoIncidencia.valueOf(rs.getString("tipo")));
        String prioridad = rs.getString("prioridad");
        dto.setPrioridad(prioridad == null ? null : TipoPrioridad.valueOf(prioridad));
        dto.setDescripcion(rs.getString("descripcion"));
        dto.setDescripcionZona(rs.getString("descripcion_zona"));
        dto.setAutoAsignada(rs.getObject("auto_asignada", Boolean.class));
        dto.setMomentoAceptacionAlerta(rs.getTimestamp("momento_aceptacion_alerta") == null ? null
                : rs.getTimestamp("momento_aceptacion_alerta").toLocalDateTime());
        dto.setMomentoLlegadaLugar(rs.getTimestamp("momento_llegada_lugar") == null ? null
                : rs.getTimestamp("momento_llegada_lugar").toLocalDateTime());
        dto.setEstado(EstadoIncidencia.valueOf(rs.getString("estado")));
        dto.setMomentoResolucion(rs.getTimestamp("momento_resolucion") == null ? null
                : rs.getTimestamp("momento_resolucion").toLocalDateTime());
        dto.setInformeResolucion(rs.getString("informe_resolucion"));
        dto.setResueltaPor(rs.getString("resuelta_por"));
        String origenResolucion = rs.getString("origen_resolucion");
        dto.setOrigenResolucion(origenResolucion == null ? null : OrigenResolucion.valueOf(origenResolucion));
        dto.setTiempoRespuestaObjetivoMinutos(rs.getObject("objetivo_respuesta", Integer.class));
        completarOrigen(rs, dto);
        return dto;
    }

    private static EventoDto evento(ResultSet rs) throws SQLException {
        EventoDto evento = rs.getObject("llamada_id") != null ? new LlamadaDto() : new AlarmaActivaDto();
        evento.setId(rs.getLong("evento_id"));
        evento.setMomento(rs.getTimestamp("momento").toLocalDateTime());
        return evento;
    }

    private static ZonaReferenciaDto zona(ResultSet rs) throws SQLException {
        return new ZonaReferenciaDto(rs.getLong("zona_id"),
                new UrbanizacionReferenciaDto(rs.getLong("urbanizacion_id"), rs.getString("urbanizacion")),
                rs.getString("direccion"), rs.getString("zona_comun"));
    }

    private static void completarOrigen(ResultSet rs, IncidenciaDto dto) throws SQLException {
        if (rs.getObject("llamada_id") != null) {
            dto.setOrigen("Llamada telefónica");
            String nombre = rs.getString("residente_nombre");
            String apellidos = rs.getString("residente_apellidos");
            String notificante = rs.getString("llamada_notificante");
            dto.setNotificante(nombre == null ? (notificante == null || notificante.isBlank()
                    ? "Teléfono " + rs.getString("telefono") : notificante + " · " + rs.getString("telefono"))
                    : (nombre + " " + (apellidos == null ? "" : apellidos)).trim());
        } else if (rs.getObject("activacion_id") != null) {
            dto.setOrigen("Alarma");
            String tipo = rs.getString("tipo_alarma");
            dto.setNotificante("Alarma #" + rs.getLong("activacion_id") + " · "
                    + (tipo == null ? "ALARMA" : tipo.replace('_', ' ')));
        } else {
            dto.setOrigen("Evento");
            dto.setNotificante("Sistema");
        }
    }

    private static Filtro filtro(String busqueda, Long idExacto, String estado, TipoPrioridad prioridad,
                                 TipoIncidencia tipo, TipoIncidencia tipoBusqueda) {
        StringBuilder sql = new StringBuilder(" WHERE 1=1");
        MapSqlParameterSource params = new MapSqlParameterSource();
        if (idExacto != null) {
            sql.append(" AND i.id = :idExacto");
            params.addValue("idExacto", idExacto);
        } else if (busqueda != null && !busqueda.isBlank()) {
            sql.append(" AND (CAST(i.id AS TEXT) ILIKE :patron OR u.nombre ILIKE :patron")
                    .append(" OR COALESCE(i.descripcion_zona, '') ILIKE :patron");
            params.addValue("patron", "%" + busqueda.trim() + "%");
            if (tipoBusqueda != null) {
                sql.append(" OR i.tipo = :tipoBusqueda");
                params.addValue("tipoBusqueda", tipoBusqueda.name());
            }
            sql.append(')');
        }
        if (estado != null && !estado.isBlank()) {
            if (estado.equals("Pendiente")) sql.append(" AND i.estado = 'PENDIENTE'");
            else if (estado.equals("En atención")) sql.append(" AND i.estado IN ('ASIGNADA', 'EN_LUGAR')");
            else if (estado.equals("Resuelta")) sql.append(" AND i.estado = 'RESUELTA'");
            else if (estado.equals("Cancelada")) sql.append(" AND i.estado = 'CANCELADA'");
        }
        if (prioridad != null) {
            sql.append(" AND i.prioridad = :prioridad");
            params.addValue("prioridad", prioridad.name());
        }
        if (tipo != null) {
            sql.append(" AND i.tipo = :tipo");
            params.addValue("tipo", tipo.name());
        }
        return new Filtro(sql.toString(), params);
    }

    private record Fila(IncidenciaDto incidencia, long total) { }
    private record Filtro(String sql, MapSqlParameterSource params) { }
}
