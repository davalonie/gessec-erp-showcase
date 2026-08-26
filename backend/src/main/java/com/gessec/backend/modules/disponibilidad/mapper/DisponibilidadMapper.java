package com.gessec.backend.modules.disponibilidad.mapper;

import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadCreateDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadUpdateDto;
import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = EmpleadoMapper.class)
public interface DisponibilidadMapper
        extends MapperInterface<DisponibilidadEntity, DisponibilidadDto, DisponibilidadCreateDto, DisponibilidadUpdateDto> {
    
    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    DisponibilidadEntity toEntityFromCreateDto(DisponibilidadCreateDto disponibilidadCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    List<DisponibilidadEntity> toEntityListFromCreateDtos(List<DisponibilidadCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    void updateEntityFromDto(DisponibilidadUpdateDto disponibilidadUpdateDto, @MappingTarget DisponibilidadEntity disponibilidadEntity);
    
}
