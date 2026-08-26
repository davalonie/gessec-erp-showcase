package com.gessec.backend.modules.vehiculos.mapper;


import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.dto.VehiculoCreateDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

@Mapper(componentModel = "spring")
public interface VehiculoMapper
        extends MapperInterface<VehiculoEntity, VehiculoDto, VehiculoCreateDto, VehiculoUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    VehiculoEntity toEntityFromCreateDto(VehiculoCreateDto dto);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(VehiculoUpdateDto dto, @MappingTarget VehiculoEntity entity);

}
