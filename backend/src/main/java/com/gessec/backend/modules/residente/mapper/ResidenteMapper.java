package com.gessec.backend.modules.residente.mapper;

import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.dto.ResidenteCreateDto;
import com.gessec.backend.modules.residente.dto.ResidenteUpdateDto;
import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.dto.ResidenteCreateDto;
import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.residente.dto.ResidenteUpdateDto;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = ZonaMapper.class)
public interface ResidenteMapper
        extends MapperInterface<ResidenteEntity, ResidenteDto, ResidenteCreateDto, ResidenteUpdateDto> {
    
    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "residencia", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    ResidenteEntity toEntityFromCreateDto(ResidenteCreateDto residenteCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "residencia", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    List<ResidenteEntity> toEntityListFromCreateDtos(List<ResidenteCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "residencia", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(ResidenteUpdateDto residenteUpdateDto, @MappingTarget ResidenteEntity residenteEntity);


}
