package com.gessec.backend.modules.contrato.mapper;

import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import com.gessec.backend.modules.contrato.dto.ContratoCreateDto;
import com.gessec.backend.modules.contrato.dto.ContratoUpdateDto;
import com.gessec.backend.modules.contrato.dto.ContratoDto;
import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = UrbanizacionMapper.class)
public interface ContratoMapper
        extends MapperInterface<ContratoEntity, ContratoDto, ContratoCreateDto, ContratoUpdateDto> {
    
    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    ContratoEntity toEntityFromCreateDto(ContratoCreateDto contratoCreateDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    List<ContratoEntity> toEntityListFromCreateDtos(List<ContratoCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    void updateEntityFromDto(ContratoUpdateDto contratoUpdateDto, @MappingTarget ContratoEntity contratoEntity);
    
}
