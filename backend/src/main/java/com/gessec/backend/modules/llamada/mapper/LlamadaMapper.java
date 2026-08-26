package com.gessec.backend.modules.llamada.mapper;

import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.dto.LlamadaCreateDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = EmpleadoMapper.class)
public interface LlamadaMapper
        extends MapperInterface<LlamadaEntity, LlamadaDto, LlamadaCreateDto, LlamadaUpdateDto> {

    @Override
    @Mapping(target = "incidenciaAsociadaId", ignore = true)
    LlamadaDto toDto(LlamadaEntity entity);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "operador", ignore = true)
    @Mapping(target = "residente", ignore = true)
    @Mapping(target = "notificante", ignore = true)
    LlamadaEntity toEntityFromCreateDto(LlamadaCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "operador", ignore = true)
    @Mapping(target = "residente", ignore = true)
    @Mapping(target = "notificante", ignore = true)
    List<LlamadaEntity> toEntityListFromCreateDtos(List<LlamadaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "operador", ignore = true)
    @Mapping(target = "residente", ignore = true)
    @Mapping(target = "notificante", ignore = true)
    void updateEntityFromDto(LlamadaUpdateDto updateDto, @MappingTarget LlamadaEntity entity);

}
