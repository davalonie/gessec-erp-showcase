package com.gessec.backend.modules.zona.mapper;

import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunCreateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = UrbanizacionMapper.class)
public interface ZonaComunMapper
        extends MapperInterface<ZonaComunEntity, ZonaComunDto, ZonaComunCreateDto, ZonaComunUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "tipoZona", ignore = true)
    ZonaComunEntity toEntityFromCreateDto(ZonaComunCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    List<ZonaComunEntity> toEntityListFromCreateDtos(List<ZonaComunCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    void updateEntityFromDto(ZonaComunUpdateDto updateDto, @MappingTarget ZonaComunEntity entity);

}
