package com.gessec.backend.modules.alarmaactiva.controller;

import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.alarmaactiva.dto.ActivacionEstadisticasDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.repository.ActivacionListadoJdbcRepository;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.utils.dto.ResumenListado;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.Locale;
import java.util.Map;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/alarmas_activas")
public class ActivacionListadoController {

    private final ActivacionListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/resumen")
    public ResumenListado<ActivacionEstadisticasDto> resumen() {
        return cache.obtener("activaciones:resumen", () -> {
            ActivacionListadoJdbcRepository.Resumen r = listadoRepository.resumen();
            return new ResumenListado<>(r.estadisticas(), Map.of("urbanizaciones", r.urbanizaciones()));
        });
    }

    @GetMapping("/listado")
    public PaginaConEstadisticas<AlarmaActivaDto, ActivacionEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) String estado,
            @RequestParam(required = false) String urbanizacion,
            Pageable pageable) {

        com.gessec.backend.shared.jdbc.ResultadoJdbc<AlarmaActivaDto> resultado = listadoRepository.buscar(
                textoVacio(busqueda), estado(estado), textoVacio(normalizarTodas(urbanizacion)),
                pageable.getPageNumber(), pageable.getPageSize());
        ResumenListado<ActivacionEstadisticasDto> resumen = resumen();

        return PaginaConEstadisticas.de(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(), resultado.total(),
                resumen.estadisticas(), resumen.opcionesFiltro());
    }

    private static String normalizarTodas(String valor) {
        return valor == null || valor.isBlank() || valor.equalsIgnoreCase("Todas") ? null : valor;
    }

    private static String textoVacio(String valor) {
        return valor == null ? "" : valor.trim();
    }

    private static EstadoActivacion estado(String valor) {
        if (valor == null || valor.isBlank() || valor.equalsIgnoreCase("Todos")) return null;
        try {
            return EstadoActivacion.valueOf(valor.trim().toUpperCase(Locale.ROOT).replace(' ', '_'));
        } catch (IllegalArgumentException ex) {
            return null;
        }
    }
}
