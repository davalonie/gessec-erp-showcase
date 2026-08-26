package com.gessec.backend.modules.patrulla.controller;

import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.dto.PatrullaCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaUpdateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadResultadoDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadSolicitudDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaConTurnoCreateDto;
import com.gessec.backend.modules.patrulla.service.PatrullaCreacionService;
import com.gessec.backend.modules.patrulla.repository.PatrullaDisponibilidadJdbcRepository;
import com.gessec.backend.modules.patrulla.service.PatrullaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.LocalTime;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import jakarta.validation.Valid;
import jakarta.validation.constraints.Size;
import java.util.List;

@RestController
@RequestMapping("/api/v1/patrullas")
public class PatrullaController
        extends AbstractController<PatrullaEntity, PatrullaDto, PatrullaCreateDto, PatrullaUpdateDto, Long> {

    private final PatrullaDisponibilidadJdbcRepository disponibilidadRepository;
    private final PatrullaCreacionService creacionService;

    public PatrullaController(PatrullaService patrullaService,
            PatrullaDisponibilidadJdbcRepository disponibilidadRepository,
            PatrullaCreacionService creacionService) {
        super(patrullaService);
        this.disponibilidadRepository = disponibilidadRepository;
        this.creacionService = creacionService;
    }

    @GetMapping("/disponibilidad")
    public PatrullaDisponibilidadDto disponibilidad(@RequestParam LocalDate fecha,
            @RequestParam LocalTime horaInicio, @RequestParam LocalTime horaFin) {
        LocalDateTime inicio = fecha.atTime(horaInicio);
        LocalDateTime fin = fecha.plusDays(!horaFin.isAfter(horaInicio) ? 1 : 0).atTime(horaFin);
        return disponibilidadRepository.obtener(fecha, inicio, fin);
    }

    @PostMapping("/disponibilidad/lote")
    public List<PatrullaDisponibilidadResultadoDto> disponibilidadLote(
            @RequestBody @Size(max = 64) List<@Valid PatrullaDisponibilidadSolicitudDto> solicitudes) {
        return disponibilidadRepository.obtenerLote(solicitudes);
    }

    @PostMapping("/crear-con-turno")
    public PatrullaDto crearConTurno(@Valid @RequestBody PatrullaConTurnoCreateDto request) {
        return creacionService.crearConTurno(request);
    }

    @PostMapping("/repetir-semana")
    public List<PatrullaDto> repetirSemana(
            @Valid @RequestBody List<@Valid PatrullaConTurnoCreateDto> requests) {
        return creacionService.crearSemana(requests);
    }

}
