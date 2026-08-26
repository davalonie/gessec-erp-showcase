package com.gessec.backend.modules.alarmaactiva.mapper;


import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.dto.AlarmaCreateDto;
import com.gessec.backend.modules.alarma.dto.AlarmaUpdateDto;
import com.gessec.backend.modules.alarma.mapper.AlarmaMapper;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = AlarmaMapper.class)
public interface AlarmaActivaMapper
        extends MapperInterface<AlarmaActivaEntity, AlarmaActivaDto, AlarmaActivaCreateDto, AlarmaActivaUpdateDto> {

    @Override
    @Mapping(target = "incidenciaAsociadaId", ignore = true)
    AlarmaActivaDto toDto(AlarmaActivaEntity entity);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "momento", ignore = true)
    @Mapping(target = "alarma", ignore = true)
    @Mapping(target = "estadoActivacion", ignore = true)
    @Mapping(target = "ultimoDisparo", ignore = true)
    AlarmaActivaEntity toEntityFromCreateDto(AlarmaActivaCreateDto alarmaActivaCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "momento", ignore = true)
    @Mapping(target = "alarma", ignore = true)
    List<AlarmaActivaEntity> toEntityListFromCreateDtos(List<AlarmaActivaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "momento", ignore = true)
    @Mapping(target = "alarma", ignore = true)
    void updateEntityFromDto(AlarmaActivaUpdateDto alarmaUpdateDto, @MappingTarget AlarmaActivaEntity alarmaEntity);

}
