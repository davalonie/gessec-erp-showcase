package com.gessec.backend.modules.vehiculos.controller;


import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.dto.VehiculoCreateDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoUpdateDto;
import com.gessec.backend.modules.vehiculos.service.VehiculoService;
import com.gessec.backend.modules.vehiculos.repository.VehiculoListadoJdbcRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import com.gessec.backend.shared.utils.dto.PaginaSimple;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/vehiculos")
public class VehiculosController
        extends AbstractController<VehiculoEntity, VehiculoDto, VehiculoCreateDto, VehiculoUpdateDto, Long> {

    private final VehiculoListadoJdbcRepository listadoRepository;

    public VehiculosController(VehiculoService vehiculoService, VehiculoListadoJdbcRepository listadoRepository){
        super(vehiculoService);
        this.listadoRepository = listadoRepository;
    }

    @GetMapping("/listado")
    public PaginaSimple<VehiculoDto> listado(@RequestParam(required = false) String busqueda, Pageable pageable) {
        com.gessec.backend.shared.jdbc.ResultadoJdbc<VehiculoDto> resultado = listadoRepository.buscar(
                busqueda, pageable.getPageNumber(), pageable.getPageSize());
        int paginas = pageable.getPageSize() <= 0 ? 0
                : (int) Math.ceil((double) resultado.total() / pageable.getPageSize());
        return new PaginaSimple<>(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), paginas);
    }

}
