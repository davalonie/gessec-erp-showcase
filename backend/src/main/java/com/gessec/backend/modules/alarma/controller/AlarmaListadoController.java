package com.gessec.backend.modules.alarma.controller;

import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.dto.AlarmaEstadisticasDto;
import com.gessec.backend.modules.alarma.repository.AlarmaListadoJdbcRepository;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.utils.dto.ResumenListado;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.text.Normalizer;
import java.util.Map;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/alarmas")
public class AlarmaListadoController {

    private final AlarmaListadoJdbcRepository listadoRepository;
    private final ListadoCacheService cache;

    @GetMapping("/resumen")
    public ResumenListado<AlarmaEstadisticasDto> resumen() {
        return cache.obtener("alarmas:resumen", () -> {
            AlarmaListadoJdbcRepository.Resumen r = listadoRepository.resumen();
            return new ResumenListado<>(r.estadisticas(), Map.of("urbanizaciones", r.urbanizaciones()));
        });
    }

    @GetMapping("/listado")
    public PaginaConEstadisticas<AlarmaDto, AlarmaEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) String urbanizacion,
            @RequestParam(required = false) String tipo,
            @RequestParam(required = false) String activacion,
            @RequestParam(required = false) String estado,
            Pageable pageable) {

        String busquedaNormalizada = busqueda == null ? "" : busqueda.trim();
        com.gessec.backend.shared.jdbc.ResultadoJdbc<AlarmaDto> resultado = listadoRepository.buscar(busquedaNormalizada,
                valorOTextoVacio(normalizarTodos(urbanizacion)), tipo(tipo), tipo(busquedaNormalizada),
                booleano(activacion, "Manual", "Automática"), booleano(estado, "Activas", "Inactivas"),
                pageable.getPageNumber(), pageable.getPageSize());
        ResumenListado<AlarmaEstadisticasDto> resumen = resumen();
        return PaginaConEstadisticas.de(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), resumen.estadisticas(), resumen.opcionesFiltro());
    }

    private static String normalizarTodos(String valor) {
        return valor == null || valor.isBlank() || valor.equalsIgnoreCase("Todas") ? null : valor;
    }

    private static String valorOTextoVacio(String valor) { return valor == null ? "" : valor; }

    private static Boolean booleano(String valor, String verdadero, String falso) {
        if (valor == null || valor.isBlank() || valor.equalsIgnoreCase("Todas")) return null;
        if (valor.equalsIgnoreCase(verdadero)) return true;
        if (valor.equalsIgnoreCase(falso)) return false;
        return null;
    }

    private static TipoAlarma tipo(String valor) {
        if (valor == null || valor.isBlank() || valor.equalsIgnoreCase("Todos")) return null;
        String enumName = Normalizer.normalize(valor, Normalizer.Form.NFD)
                .replaceAll("\\p{M}", "").toUpperCase().replace(' ', '_');
        try {
            return TipoAlarma.valueOf(enumName);
        } catch (IllegalArgumentException ex) {
            return null;
        }
    }
}
