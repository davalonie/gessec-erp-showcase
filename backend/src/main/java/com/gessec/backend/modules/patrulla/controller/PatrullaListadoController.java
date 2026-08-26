package com.gessec.backend.modules.patrulla.controller;

import com.gessec.backend.modules.incidencia.repository.IncidenciaRepository;
import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaEstadisticasDto;
import com.gessec.backend.modules.patrulla.mapper.PatrullaMapper;
import com.gessec.backend.modules.patrulla.repository.PatrullaListadoJdbcRepository;
import com.gessec.backend.modules.patrulla.repository.PatrullaResumenJdbcRepository;
import com.gessec.backend.modules.patrulla.repository.PatrullaRepository;
import com.gessec.backend.shared.utils.dto.PaginaConEstadisticas;
import com.gessec.backend.shared.utils.dto.ResumenListado;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.data.domain.Pageable;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.Clock;
import java.time.LocalTime;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/patrullas")
public class PatrullaListadoController {

    private final PatrullaRepository repository;
    private final PatrullaListadoJdbcRepository listadoRepository;
    private final PatrullaResumenJdbcRepository resumenRepository;
    private final PatrullaMapper mapper;
    private final IncidenciaRepository incidenciaRepository;
    private final ListadoCacheService cache;
    private final Clock clock;

    @GetMapping("/resumen")
    public ResumenListado<PatrullaEstadisticasDto> resumen() {
        return cache.obtener("patrullas:resumen", () -> {
            PatrullaResumenJdbcRepository.Resumen r = resumenRepository.resumen(LocalDateTime.now(clock));
            return new ResumenListado<>(r.estadisticas(), Map.of("urbanizaciones", r.urbanizaciones()));
        });
    }

    @Transactional(readOnly = true)
    @GetMapping("/listado")
    public PaginaConEstadisticas<PatrullaDto, PatrullaEstadisticasDto> listado(
            @RequestParam(required = false) String busqueda,
            @RequestParam(required = false) String turno,
            @RequestParam(required = false) String urbanizacion,
            @RequestParam(required = false) String estado,
            Pageable pageable) {

        LocalDateTime ahora = LocalDateTime.now(clock);
        com.gessec.backend.shared.jdbc.ResultadoJdbc<PatrullaDto> resultado = listadoRepository.buscar(
                busqueda, turno(turno), normalizar(urbanizacion, "Todas"), normalizar(estado, "Todos"),
                pageable.getPageNumber(), pageable.getPageSize(), ahora);

        ResumenListado<PatrullaEstadisticasDto> resumen = resumen();

        return PaginaConEstadisticas.de(resultado.contenido(), pageable.getPageNumber(), pageable.getPageSize(),
                resultado.total(), resumen.estadisticas(), resumen.opcionesFiltro());
    }

    private static String normalizar(String valor, String todos) {
        return valor == null || valor.isBlank() || valor.equalsIgnoreCase(todos) ? null : valor;
    }

    private static String turno(String valor) {
        String limpio = normalizar(valor, "Todos");
        if (limpio == null) return null;
        return limpio.equalsIgnoreCase("Mañana") ? "MANANA" : limpio.toUpperCase();
    }

    private static String estadoDe(PatrullaDto p, LocalDateTime ahora, Set<Long> ocupadas) {
        if (p.getTurno() == null || p.getTurno().getFechaInicio() == null
                || p.getTurno().getHoraInicio() == null || p.getTurno().getHoraFin() == null) return "Caducado";
        LocalDate fecha = p.getTurno().getFechaInicio();
        LocalTime inicioHora = p.getTurno().getHoraInicio();
        LocalTime finHora = p.getTurno().getHoraFin();
        LocalDateTime inicio = fecha.atTime(inicioHora);
        LocalDateTime fin = finHora.isAfter(inicioHora) ? fecha.atTime(finHora) : fecha.plusDays(1).atTime(finHora);
        if (ahora.isBefore(inicio)) return "Futuro";
        if (ahora.isAfter(fin)) return "Caducado";
        return ocupadas.contains(p.getId()) ? "En servicio ocupado" : "En servicio libre";
    }
}
