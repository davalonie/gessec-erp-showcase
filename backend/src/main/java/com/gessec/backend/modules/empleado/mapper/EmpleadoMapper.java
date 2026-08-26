package com.gessec.backend.modules.empleado.mapper;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.dto.EmpleadoCreateDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoUpdateDto;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring")
public interface EmpleadoMapper
        extends MapperInterface<EmpleadoEntity, EmpleadoDto, EmpleadoCreateDto, EmpleadoUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "fechaAltaEmpresa", ignore = true)
    @Mapping(target = "cuenta", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    EmpleadoEntity toEntityFromCreateDto(EmpleadoCreateDto createDto);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "fechaAltaEmpresa", ignore = true)
    @Mapping(target = "cuenta", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(EmpleadoUpdateDto updateDto, @MappingTarget EmpleadoEntity entity);
}
