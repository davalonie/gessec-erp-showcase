package com.gessec.backend.modules.residente.controller;

import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.residente.repository.ResidenteListadoJdbcRepository;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.shared.utils.dto.PaginaSimple;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/residentes")
public class ResidenteListadoController {

    private final ResidenteListadoJdbcRepository repository;

    @GetMapping("/listado")
    public PaginaSimple<ResidenteDto> listado(@RequestParam(required = false) String busqueda, Pageable pageable) {
        com.gessec.backend.shared.jdbc.ResultadoJdbc<ResidenteDto> resultado = repository.buscar(
                busqueda, pageable.getPageNumber(), pageable.getPageSize());
        int paginas = pageable.getPageSize() <= 0 ? 0
                : (int) Math.ceil((double) resultado.total() / pageable.getPageSize());
        return new PaginaSimple<>(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), paginas);
    }

    @GetMapping("/opciones-residencia")
    public List<ResidenciaDto> opcionesResidencia(@RequestParam(required = false) Long urbanizacionId) {
        return repository.opcionesResidencia(urbanizacionId);
    }
}
