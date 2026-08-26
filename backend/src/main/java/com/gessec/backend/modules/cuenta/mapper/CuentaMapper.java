package com.gessec.backend.modules.cuenta.mapper;


import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.dto.CuentaCreateDto;
import com.gessec.backend.modules.cuenta.dto.CuentaDto;
import com.gessec.backend.modules.cuenta.dto.CuentaUpdateDto;
import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = EmpleadoMapper.class)
public interface CuentaMapper
        extends MapperInterface<CuentaEntity, CuentaDto, CuentaCreateDto, CuentaUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    @Mapping(target = "activa", ignore = true)
    @Mapping(target = "cambiarContraseña", ignore = true)
    @Mapping(target = "tokensValidosDesde", ignore = true)
    CuentaEntity toEntityFromCreateDto(CuentaCreateDto CuentaCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    @Mapping(target = "tokensValidosDesde", ignore = true)
    List<CuentaEntity> toEntityListFromCreateDtos(List<CuentaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "empleado", ignore = true)
    @Mapping(target = "cambiarContraseña", ignore = true)
    @Mapping(target = "tokensValidosDesde", ignore = true)
    void updateEntityFromDto(CuentaUpdateDto CuentaUpdateDto, @MappingTarget CuentaEntity CuentaEntity);
}
