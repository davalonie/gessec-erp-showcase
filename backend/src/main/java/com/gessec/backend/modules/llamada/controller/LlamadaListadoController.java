package com.gessec.backend.modules.llamada.controller;

import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaEstadisticasDto;
import com.gessec.backend.modules.llamada.repository.LlamadaListadoJdbcRepository;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.utils.dto.ResumenListado;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/llamadas")
public class LlamadaListadoController {

    private final LlamadaListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/resumen")
    public ResumenListado<LlamadaEstadisticasDto> resumen() {
        return cache.obtener("llamadas:resumen", () -> {
            LlamadaListadoJdbcRepository.Resumen r = listadoRepository.resumen();
            return new ResumenListado<>(r.estadisticas(), Map.of("operadores", r.operadores()));
        });
    }

    @GetMapping("/listado")
    public PaginaConEstadisticas<LlamadaDto, LlamadaEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) String operador,
            Pageable pageable) {

        String filtroOperador = operador == null || operador.isBlank() || operador.equalsIgnoreCase("Todos")
                ? null : operador;
        com.gessec.backend.shared.jdbc.ResultadoJdbc<LlamadaDto> resultado = listadoRepository.buscar(
                busqueda, filtroOperador, pageable.getPageNumber(), pageable.getPageSize());
        ResumenListado<LlamadaEstadisticasDto> resumen = resumen();

        return PaginaConEstadisticas.de(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), resumen.estadisticas(), resumen.opcionesFiltro());
    }
}
