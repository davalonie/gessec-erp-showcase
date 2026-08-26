package com.gessec.backend.modules.incidencia.controller;

import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaEstadisticasDto;
import com.gessec.backend.modules.incidencia.mapper.IncidenciaMapper;
import com.gessec.backend.modules.incidencia.repository.IncidenciaRepository;
import com.gessec.backend.modules.incidencia.repository.IncidenciaListadoJdbcRepository;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.utils.dto.ResumenListado;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.PageRequest;
import org.springframework.data.domain.Pageable;
import org.springframework.data.domain.Sort;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/incidencias")
public class IncidenciaListadoController {

    private final IncidenciaRepository repository;
    private final IncidenciaMapper mapper;
    private final IncidenciaListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/resumen")
    public ResumenListado<IncidenciaEstadisticasDto> resumen() {
        return cache.obtener("incidencias:resumen",
                () -> ResumenListado.soloEstadisticas(repository.calcularEstadisticas()));
    }

    @Transactional(readOnly = true)
    @GetMapping("/por-evento/{eventoId}")
    public ResponseEntity<IncidenciaDto> porEvento(@PathVariable Long eventoId) {
        return repository.findByEventoId(eventoId).map(mapper::toDto)
                .map(ResponseEntity::ok).orElseGet(() -> ResponseEntity.noContent().build());
    }

    @Transactional(readOnly = true)
    @GetMapping("/listado")
    public PaginaConEstadisticas<IncidenciaDto, IncidenciaEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) Long idExacto,
            @RequestParam(required = false) String estado,
            @RequestParam(required = false) String prioridad,
            @RequestParam(required = false) String tipo,
            Pageable pageable) {

        String textoBusqueda = busqueda == null ? "" : busqueda.trim();
        com.gessec.backend.shared.jdbc.ResultadoJdbc<IncidenciaDto> resultado = listadoRepository.buscar(textoBusqueda, idExacto,
                todos(estado, "Todos"),
                enumVisual(TipoPrioridad.class, todos(prioridad, "Todas")),
                enumVisual(TipoIncidencia.class, todos(tipo, "Todos")),
                enumVisual(TipoIncidencia.class, textoBusqueda), pageable.getPageNumber(), pageable.getPageSize());
        return PaginaConEstadisticas.de(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), resumen().estadisticas());
    }

    private static String todos(String valor, String literal) {
        return valor == null || valor.isBlank() || valor.equalsIgnoreCase(literal) ? null : valor;
    }

    private static String textoVacio(String valor) { return valor == null ? "" : valor; }

    private static <E extends Enum<E>> E enumVisual(Class<E> clase, String valor) {
        if (valor == null || valor.isBlank()) return null;
        String nombre = java.text.Normalizer.normalize(valor.trim(), java.text.Normalizer.Form.NFD)
                .replaceAll("\\p{M}", "").toUpperCase(java.util.Locale.ROOT).replace(' ', '_');
        if (clase == TipoIncidencia.class && nombre.equals("SOLICITUD_DE_ASISTENCIA")) {
            nombre = "SOLICITUD_ASISTENCIA";
        }
        try { return Enum.valueOf(clase, nombre); } catch (IllegalArgumentException ex) { return null; }
    }
}
