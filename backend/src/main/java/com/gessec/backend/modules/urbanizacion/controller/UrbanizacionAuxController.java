package com.gessec.backend.modules.urbanizacion.controller;


import com.gessec.backend.modules.contrato.dto.ContratoDto;
import com.gessec.backend.modules.contrato.service.ContratoService;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionEstadisticasDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionListadoDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionZonaDto;
import com.gessec.backend.modules.urbanizacion.repository.UrbanizacionListadoJdbcRepository;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.service.ResidenciaService;
import com.gessec.backend.modules.zona.service.ZonaComunService;
import com.gessec.backend.modules.zona.service.ZonaService;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/urbanizaciones")
public class UrbanizacionAuxController {

    private final ZonaService zonaService;
    private final ResidenciaService residenciaService;
    private final ZonaComunService zonaComunService;
    private final ContratoService contratoService;
    private final UrbanizacionListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/{id}/zonas")
    public List<ZonaDto> getAllZonasAsociatedWith(@PathVariable Long id) {
        return zonaService.getZonasAsociatedWithUrbanizacion(id);
    }

    @GetMapping("/{id}/residencias")
    public List<ResidenciaDto> getResidenciasAsociatedWith(@PathVariable Long id) {
        return residenciaService.getByUrbanizacion(id);
    }

    @GetMapping("/{id}/zonas-comunes")
    public List<ZonaComunDto> getZonasComunesAsociatedWith(@PathVariable Long id) {
        return zonaComunService.getByUrbanizacion(id);
    }

    @GetMapping("/{id}/contratos")
    public List<ContratoDto> getAllContratosAsociatedWith(@PathVariable Long id) {
        return contratoService.getContratosAsociatedWithUrbanizacion(id);
    }

    @GetMapping("/{id}/zonas-listado")
    public List<UrbanizacionZonaDto> getZonasListado(@PathVariable Long id) {
        return listadoRepository.zonas(id);
    }

    /** Listado, filtros, contrato efectivo y paginación resueltos en PostgreSQL. */
    @GetMapping("/listado")
    public PaginaConEstadisticas<UrbanizacionListadoDto, UrbanizacionEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) String contrato,
            Pageable pageable) {

        com.gessec.backend.shared.jdbc.ResultadoJdbc<UrbanizacionListadoDto> resultado = listadoRepository.buscar(
                busqueda, contrato, pageable.getPageNumber(), pageable.getPageSize());
        UrbanizacionEstadisticasDto estadisticas = cache.obtener(
                "urbanizaciones:estadisticas", listadoRepository::estadisticas);

        return PaginaConEstadisticas.de(
                resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(), resultado.total(), estadisticas);
    }

}
