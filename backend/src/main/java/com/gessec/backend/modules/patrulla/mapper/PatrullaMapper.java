package com.gessec.backend.modules.patrulla.mapper;

import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.dto.PatrullaCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaUpdateDto;
import com.gessec.backend.modules.turno.mapper.TurnoMapper;
import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.vehiculos.mapper.VehiculoMapper;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = {VehiculoMapper.class, TurnoMapper.class, UrbanizacionMapper.class, EmpleadoMapper.class})
public interface PatrullaMapper
        extends MapperInterface<PatrullaEntity, PatrullaDto, PatrullaCreateDto, PatrullaUpdateDto> {

    @Override
    @Mapping(target = "estado", ignore = true)
    PatrullaDto toDto(PatrullaEntity entity);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "vehiculo", ignore = true)
    @Mapping(target = "turno", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "vigilanteJefe", ignore = true)
    @Mapping(target = "vigilantes", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    PatrullaEntity toEntityFromCreateDto(PatrullaCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "vehiculo", ignore = true)
    @Mapping(target = "turno", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "vigilanteJefe", ignore = true)
    @Mapping(target = "vigilantes", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    List<PatrullaEntity> toEntityListFromCreateDtos(List<PatrullaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "vehiculo", ignore = true)
    @Mapping(target = "turno", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "vigilanteJefe", ignore = true)
    @Mapping(target = "vigilantes", ignore = true)
    @Mapping(target = "enAlta", ignore = true)
    @Mapping(target = "fechaBaja", ignore = true)
    @Mapping(target = "motivoBaja", ignore = true)
    @Mapping(target = "autorBaja", ignore = true)
    void updateEntityFromDto(PatrullaUpdateDto updateDto, @MappingTarget PatrullaEntity entity);

}
