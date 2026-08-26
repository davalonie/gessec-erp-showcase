package com.gessec.backend.modules.alarma.mapper;

import com.gessec.backend.modules.alarma.dto.AlarmaCreateDto;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.dto.AlarmaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = ZonaMapper.class)
public interface AlarmaMapper
        extends MapperInterface<AlarmaEntity, AlarmaDto, AlarmaCreateDto, AlarmaUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "activa", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    AlarmaEntity toEntityFromCreateDto(AlarmaCreateDto alarmaCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    List<AlarmaEntity> toEntityListFromCreateDtos(List<AlarmaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(AlarmaUpdateDto alarmaUpdateDto, @MappingTarget AlarmaEntity alarmaEntity);

}
