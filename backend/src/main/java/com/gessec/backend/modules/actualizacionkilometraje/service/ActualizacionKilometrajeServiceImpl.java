package com.gessec.backend.modules.actualizacionkilometraje.service;

import com.gessec.backend.modules.actualizacionkilometraje.domain.ActualizacionKilometrajeEntity;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeCreateDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeUpdateDto;
import com.gessec.backend.modules.actualizacionkilometraje.mapper.ActualizacionKilometrajeMapper;
import com.gessec.backend.modules.actualizacionkilometraje.repository.ActualizacionKilometrajeRepository;
import com.gessec.backend.modules.turno.service.TurnoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;

import java.time.LocalDateTime;
import java.time.Clock;
import java.util.List;

@Service
public class ActualizacionKilometrajeServiceImpl
        extends AbstractService<ActualizacionKilometrajeEntity, ActualizacionKilometrajeDto,
        ActualizacionKilometrajeCreateDto, ActualizacionKilometrajeUpdateDto, Long>
        implements ActualizacionKilometrajeService {

    private final ActualizacionKilometrajeRepository repository;
    private final ActualizacionKilometrajeMapper mapper;
    private final TurnoService turnoService;
    private final Clock clock;

    public ActualizacionKilometrajeServiceImpl(ActualizacionKilometrajeRepository repository,
                                               ActualizacionKilometrajeMapper mapper,
                                               TurnoService turnoService, Clock clock) {
        super(repository, mapper);
        this.repository = repository;
        this.mapper = mapper;
        this.turnoService = turnoService;
        this.clock = clock;
    }

    @Override
    public void resolveRelations(ActualizacionKilometrajeCreateDto createDto, ActualizacionKilometrajeEntity entity) {
        entity.setTurno(turnoService.getEntityById(createDto.getTurnoId()));

        if (entity.getMomento() == null) {
            entity.setMomento(LocalDateTime.now(clock));
        }
        if (entity.getIncidencia() == null) {
            entity.setIncidencia(false);
        }
    }

    @Override
    public void resolveRelations(List<ActualizacionKilometrajeCreateDto> createDtos,
                                 List<ActualizacionKilometrajeEntity> entities) {
        for (int i = 0; i < entities.size(); i++) {
            ActualizacionKilometrajeEntity entity = entities.get(i);
            entity.setTurno(turnoService.getEntityById(createDtos.get(i).getTurnoId()));

            if (entity.getMomento() == null) {
                entity.setMomento(LocalDateTime.now(clock));
            }
            if (entity.getIncidencia() == null) {
                entity.setIncidencia(false);
            }
        }
    }

    @Override
    public void resolveUpdateRelations(ActualizacionKilometrajeUpdateDto updateDto, ActualizacionKilometrajeEntity entity) {
        if (updateDto.getTurnoId() != null) {
            entity.setTurno(turnoService.getEntityById(updateDto.getTurnoId()));
        }
    }

    @Override
    public String entityName() {
        return "ActualizacionKilometraje";
    }

    @Override
    public List<ActualizacionKilometrajeDto> getByTurno(Long turnoId) {
        return mapper.toDtoList(repository.findByTurnoId(turnoId));
    }
}
