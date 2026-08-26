package com.gessec.backend.modules.patrulla.service;

import com.gessec.backend.modules.patrulla.dto.PatrullaConTurnoCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.repository.TurnoRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import com.gessec.backend.shared.exception.DomainException;
import org.springframework.http.HttpStatus;
import java.util.List;
import java.time.Clock;
import java.time.ZoneId;

@Service
@RequiredArgsConstructor
public class PatrullaCreacionService {

    private final PatrullaService patrullaService;
    private final TurnoRepository turnoRepository;
    private final Clock clock;

    @Transactional
    public PatrullaDto crearConTurno(PatrullaConTurnoCreateDto request) {
        if (!request.fechaInicio().atTime(request.tipoDeTurno().horaInicio())
                .atZone(ZoneId.of("Europe/Madrid")).toInstant().isAfter(clock.instant())) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "El turno debe comenzar después de la fecha y hora actuales de Madrid.");
        }
        turnoRepository.insertarSiNoExiste(request.fechaInicio(), request.tipoDeTurno().horaInicio(),
                request.tipoDeTurno().horaFin(), request.tipoDeTurno().name());
        TurnoEntity turno = turnoRepository.findByFechaInicioAndTipoDeTurnoForUpdate(
                request.fechaInicio(), request.tipoDeTurno()).orElseThrow();

        PatrullaCreateDto patrulla = new PatrullaCreateDto();
        patrulla.setTurnoId(turno.getId());
        patrulla.setVehiculoId(request.vehiculoId());
        patrulla.setUrbanizacionId(request.urbanizacionId());
        patrulla.setVigilanteJefeId(request.vigilanteJefeId());
        patrulla.setVigilanteIds(request.vigilanteIds());
        patrulla.setLatitud(request.latitud());
        patrulla.setLongitud(request.longitud());
        return patrullaService.create(patrulla);
    }

    @Transactional
    public List<PatrullaDto> crearSemana(List<PatrullaConTurnoCreateDto> requests) {
        if (requests == null || requests.isEmpty() || requests.size() > 200) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "La repetición debe contener entre 1 y 200 patrullas.");
        }
        return requests.stream().map(this::crearConTurno).toList();
    }
}
