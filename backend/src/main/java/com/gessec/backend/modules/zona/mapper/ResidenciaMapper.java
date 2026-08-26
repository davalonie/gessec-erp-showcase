package com.gessec.backend.modules.zona.mapper;

import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaCreateDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = UrbanizacionMapper.class)
public interface ResidenciaMapper
        extends MapperInterface<ResidenciaEntity, ResidenciaDto, ResidenciaCreateDto, ResidenciaUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "tipoZona", ignore = true)
    ResidenciaEntity toEntityFromCreateDto(ResidenciaCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    List<ResidenciaEntity> toEntityListFromCreateDtos(List<ResidenciaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    void updateEntityFromDto(ResidenciaUpdateDto updateDto, @MappingTarget ResidenciaEntity entity);

}
