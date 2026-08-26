package com.gessec.backend.modules.empleado.controller;

import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadDto;
import com.gessec.backend.modules.disponibilidad.service.DisponibilidadService;
import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import com.gessec.backend.modules.empleado.dto.EmpleadoEstadisticasDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDetalleDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoListadoDto;
import com.gessec.backend.modules.empleado.repository.EmpleadoRepository;
import com.gessec.backend.modules.empleado.repository.EmpleadoListadoJdbcRepository;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionDto;
import com.gessec.backend.modules.habilitacion.service.HabilitacionService;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/empleados")
public class EmpleadoAuxController {

    private final HabilitacionService habilitacionService;
    private final DisponibilidadService disponibilidadService;
    private final EmpleadoListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/{id}/habilitaciones")
    public List<HabilitacionDto> getAllHabilitacionesAsociatedWith(@PathVariable Long id) {
        return habilitacionService.getHabilitacionesAsociatedWithEmpleado(id);
    }

    @GetMapping("/{id}/disponibilidades")
    public List<DisponibilidadDto> getAllDisponibilidadesAsociatedWith(@PathVariable Long id) {
        return disponibilidadService.getDisponibilidadesAsociatedWithEmpleado(id);
    }

    @GetMapping("/{id}/detalle")
    public EmpleadoDetalleDto detalle(@PathVariable Long id) {
        return listadoRepository.detalle(id);
    }

    /**
     * Listado paginado + estadísticas en una sola respuesta (una petición). El total
     * de la paginación se toma de las estadísticas (mismos filtros), evitando la
     * query de count por separado.
     */
    @GetMapping("/listado")
    public PaginaConEstadisticas<EmpleadoListadoDto, EmpleadoEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) TipoEmpleado tipo,
            Pageable pageable) {

        com.gessec.backend.shared.jdbc.ResultadoJdbc<EmpleadoListadoDto> resultado = listadoRepository.buscar(
                busqueda, tipo, pageable.getPageNumber(), pageable.getPageSize());
        EmpleadoEstadisticasDto estadisticas = cache.obtener(
                "empleados:estadisticas", listadoRepository::estadisticas);

        return PaginaConEstadisticas.de(
                resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), estadisticas);
    }
}
