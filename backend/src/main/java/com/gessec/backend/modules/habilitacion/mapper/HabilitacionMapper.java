package com.gessec.backend.modules.habilitacion.mapper;

import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionCreateDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionUpdateDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = EmpleadoMapper.class)
public interface HabilitacionMapper
        extends MapperInterface<HabilitacionEntity, HabilitacionDto, HabilitacionCreateDto, HabilitacionUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    HabilitacionEntity toEntityFromCreateDto(HabilitacionCreateDto habilitacionCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    List<HabilitacionEntity> toEntityListFromCreateDtos(List<HabilitacionCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    void updateEntityFromDto(HabilitacionUpdateDto habilitacionUpdateDto, @MappingTarget HabilitacionEntity habilitacionEntity);
}
