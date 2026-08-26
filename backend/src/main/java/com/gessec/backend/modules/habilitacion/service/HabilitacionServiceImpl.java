package com.gessec.backend.modules.habilitacion.service;


import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionCreateDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionUpdateDto;
import com.gessec.backend.modules.habilitacion.mapper.HabilitacionMapper;
import com.gessec.backend.modules.habilitacion.repository.HabilitacionRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import com.gessec.backend.shared.exception.DomainException;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.time.Clock;
import java.time.LocalDate;
import java.time.ZoneId;

@Service
public class HabilitacionServiceImpl
        extends AbstractService<HabilitacionEntity, HabilitacionDto, HabilitacionCreateDto, HabilitacionUpdateDto, Long>
        implements HabilitacionService {

    private final HabilitacionRepository habilitacionRepository;
    private final HabilitacionMapper habilitacionMapper;
    private final EmpleadoService empleadoService;
    private final Clock clock;

    public HabilitacionServiceImpl(HabilitacionRepository repository, HabilitacionMapper mapper,
                                   EmpleadoService empleadoService, Clock clock) {
        super(repository, mapper);
        this.habilitacionRepository = repository;
        this.habilitacionMapper = mapper;
        this.empleadoService = empleadoService;
        this.clock = clock;
    }

    @Override
    public void resolveRelations(HabilitacionCreateDto habilitacionCreateDto, HabilitacionEntity habilitacionEntity) {
        EmpleadoEntity empleadoEntity = empleadoService.getEntityById(habilitacionCreateDto.getEmpleadoId());

        habilitacionEntity.setEmpleado(empleadoEntity);
    }

    @Override
    public void resolveRelations(List<HabilitacionCreateDto> habilitacionCreateDtos, List<HabilitacionEntity> habilitacionEntities) {
        for(int i = 0; i < habilitacionCreateDtos.size(); i++){
            EmpleadoEntity empleadoEntity = empleadoService.getEntityById(habilitacionCreateDtos.get(i).getEmpleadoId());

            habilitacionEntities.get(i).setEmpleado(empleadoEntity);
        }
    }

    @Override
    public void resolveUpdateRelations(HabilitacionUpdateDto habilitacionUpdateDto, HabilitacionEntity habilitacionEntity) {
        if (habilitacionUpdateDto.getEmpleadoId() != null) {
            EmpleadoEntity empleadoEntity = empleadoService.getEntityById(habilitacionUpdateDto.getEmpleadoId());
            habilitacionEntity.setEmpleado(empleadoEntity);
        }

        if (habilitacionEntity.getFechaObtencion() != null
                && habilitacionEntity.getFechaCaducidad() != null
                && habilitacionEntity.getFechaCaducidad().isBefore(habilitacionEntity.getFechaObtencion())) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "La fecha de caducidad no puede ser anterior a la fecha de obtención.");
        }
    }

    @Override
    public String entityName() {
        return "Habilitacion";
    }

    @Override
    @Transactional(readOnly = true)
    public List<HabilitacionDto> getHabilitacionesAsociatedWithEmpleado(Long id) {
        return habilitacionMapper.toDtoList(habilitacionRepository.findAllByEmpleadoId(id));
    }

    @Override
    @Transactional(readOnly = true)
    public List<HabilitacionDto> getProximasACaducar(int dias) {
        LocalDate hoy = LocalDate.now(clock.withZone(ZoneId.of("Europe/Madrid")));
        return habilitacionMapper.toDtoList(
                habilitacionRepository.findProximasACaducar(hoy, hoy.plusDays(dias)));
    }
}
