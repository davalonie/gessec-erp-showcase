package com.gessec.backend.modules.disponibilidad.service;


import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadCreateDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadUpdateDto;
import com.gessec.backend.modules.disponibilidad.mapper.DisponibilidadMapper;
import com.gessec.backend.modules.disponibilidad.repository.DisponibilidadRepository;
import com.gessec.backend.modules.disponibilidad.service.DisponibilidadService;
import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.stereotype.Service;
import org.springframework.http.HttpStatus;
import com.gessec.backend.shared.exception.DomainException;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;

@Service
public class DisponibilidadServiceImpl
        extends AbstractService<DisponibilidadEntity, DisponibilidadDto, DisponibilidadCreateDto, DisponibilidadUpdateDto, Long>
        implements DisponibilidadService {

    private final DisponibilidadRepository disponibilidadRepository;
    private final DisponibilidadMapper disponibilidadMapper;
    private final EmpleadoService empleadoService;
    private final ListadoCacheService cache;

    public DisponibilidadServiceImpl(DisponibilidadRepository repository, DisponibilidadMapper mapper,
                                      EmpleadoService empleadoService, ListadoCacheService cache) {
        super(repository, mapper);
        this.disponibilidadRepository = repository;
        this.disponibilidadMapper = mapper;
        this.empleadoService = empleadoService;
        this.cache = cache;
    }

    @Override
    public void resolveRelations(DisponibilidadCreateDto disponibilidadCreateDto, DisponibilidadEntity disponibilidadEntity) {
        EmpleadoEntity empleadoEntity = empleadoService.getEntityById(disponibilidadCreateDto.getEmpleadoId());

        disponibilidadEntity.setEmpleado(empleadoEntity);
    }

    @Override
    public void resolveRelations(List<DisponibilidadCreateDto> disponibilidadCreateDtos, List<DisponibilidadEntity> disponibilidadEntities) {
        for(int i = 0; i < disponibilidadCreateDtos.size(); i++){
            EmpleadoEntity empleadoEntity = empleadoService.getEntityById(disponibilidadCreateDtos.get(i).getEmpleadoId());

            disponibilidadEntities.get(i).setEmpleado(empleadoEntity);
        }
    }

    @Override
    public void resolveUpdateRelations(DisponibilidadUpdateDto disponibilidadUpdateDto, DisponibilidadEntity disponibilidadEntity) {
        if (disponibilidadUpdateDto.getEmpleadoId() != null) {
            EmpleadoEntity empleadoEntity = empleadoService.getEntityById(disponibilidadUpdateDto.getEmpleadoId());
            disponibilidadEntity.setEmpleado(empleadoEntity);
        }

        if (disponibilidadEntity.getFechaInicio() != null
                && disponibilidadEntity.getFechaFin() != null
                && disponibilidadEntity.getFechaFin().isBefore(disponibilidadEntity.getFechaInicio())) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "La fecha de fin no puede ser anterior a la fecha de inicio.");
        }
    }

    @Override
    public String entityName() {
        return "Disponibilidad";
    }

    @Override protected void afterMutation() { cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.EMPLEADOS); }

    @Override
    @Transactional(readOnly = true)
    public List<DisponibilidadDto> getDisponibilidadesAsociatedWithEmpleado(Long id) {
        return disponibilidadMapper.toDtoList(disponibilidadRepository.findAllByEmpleadoId(id));
    }
}
