package com.gessec.backend.modules.urbanizacion.mapper;


import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaUpdateDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionCreateDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring")
public interface UrbanizacionMapper
        extends MapperInterface<UrbanizacionEntity, UrbanizacionDto, UrbanizacionCreateDto, UrbanizacionUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    UrbanizacionEntity toEntityFromCreateDto(UrbanizacionCreateDto dto);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(UrbanizacionUpdateDto dto, @MappingTarget UrbanizacionEntity entity);

}
