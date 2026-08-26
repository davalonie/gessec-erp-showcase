package com.gessec.backend.modules.actualizacionkilometraje.mapper;

import com.gessec.backend.modules.actualizacionkilometraje.domain.ActualizacionKilometrajeEntity;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeCreateDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeUpdateDto;
import com.gessec.backend.modules.turno.mapper.TurnoMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = TurnoMapper.class)
public interface ActualizacionKilometrajeMapper
        extends MapperInterface<ActualizacionKilometrajeEntity, ActualizacionKilometrajeDto,
        ActualizacionKilometrajeCreateDto, ActualizacionKilometrajeUpdateDto> {

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "turno", ignore = true)
    ActualizacionKilometrajeEntity toEntityFromCreateDto(ActualizacionKilometrajeCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "turno", ignore = true)
    List<ActualizacionKilometrajeEntity> toEntityListFromCreateDtos(List<ActualizacionKilometrajeCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "turno", ignore = true)
    void updateEntityFromDto(ActualizacionKilometrajeUpdateDto updateDto, @MappingTarget ActualizacionKilometrajeEntity entity);

}
