package com.gessec.backend.modules.turno.service;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.dto.TurnoCreateDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.turno.dto.TurnoUpdateDto;
import com.gessec.backend.modules.turno.mapper.TurnoMapper;
import com.gessec.backend.modules.turno.repository.TurnoRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.http.HttpStatus;
import com.gessec.backend.shared.exception.DomainException;

import java.time.Clock;
import java.time.DateTimeException;
import java.time.LocalDateTime;
import java.time.ZoneId;
import java.util.List;

@Service
public class TurnoServiceImpl
        extends AbstractService<TurnoEntity, TurnoDto, TurnoCreateDto, TurnoUpdateDto, Long>
        implements TurnoService {

    private static final ZoneId ZONA_NEGOCIO = ZoneId.of("Europe/Madrid");
    private final Clock clock;

    public TurnoServiceImpl(TurnoRepository turnoRepository, TurnoMapper turnoMapper, Clock clock) {
        super(turnoRepository, turnoMapper);
        this.clock = clock;
    }

    @Override
    public void resolveRelations(TurnoCreateDto createDto, TurnoEntity entity) {
        aplicarFranjaCanonica(entity);
        validarInicioFuturo(entity.getFechaInicio(), entity.getHoraInicio());
    }

    @Override
    public void resolveRelations(List<TurnoCreateDto> createDtos, List<TurnoEntity> entities) {
        for (TurnoEntity entity : entities) {
            aplicarFranjaCanonica(entity);
            validarInicioFuturo(entity.getFechaInicio(), entity.getHoraInicio());
        }
    }

    @Override
    public void resolveUpdateRelations(TurnoUpdateDto updateDto, TurnoEntity entity) {
        aplicarFranjaCanonica(entity);
    }

    @Override
    public String entityName() {
        return "Turno";
    }

    private static void aplicarFranjaCanonica(TurnoEntity entity) {
        if (entity.getTipoDeTurno() == null) return;
        entity.setHoraInicio(entity.getTipoDeTurno().horaInicio());
        entity.setHoraFin(entity.getTipoDeTurno().horaFin());
    }

    private void validarInicioFuturo(java.time.LocalDate fecha, java.time.LocalTime hora) {
        if (fecha == null || hora == null) return;
        try {
            if (!fecha.atTime(hora).atZone(ZONA_NEGOCIO).toInstant().isAfter(clock.instant())) {
                throw new DomainException(HttpStatus.BAD_REQUEST,
                        "El turno debe comenzar después de la fecha y hora actuales de Madrid.");
            }
        } catch (DateTimeException exception) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "La fecha y hora del turno no son válidas en la zona horaria de Madrid.");
        }
    }
}
