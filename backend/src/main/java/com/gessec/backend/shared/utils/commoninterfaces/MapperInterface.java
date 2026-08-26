package com.gessec.backend.shared.utils.commoninterfaces;

import org.mapstruct.BeanMapping;
import org.mapstruct.Mapping;
import org.mapstruct.MappingTarget;
import org.mapstruct.NullValuePropertyMappingStrategy;

import java.util.List;


/**
 * Habra que añadir un @Mapping ignore a los elementos que haya que mapear a mano, es decir, con los metodos abstractos del service de resolver relaciones
 * @param <ENTITY>
 * @param <DTO>
 * @param <CREATE_DTO>
 * @param <UPDATE_DTO>
 */
public interface MapperInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO> {

    DTO toDto(ENTITY entity);

    @Mapping(target = "id", ignore = true)
    ENTITY toEntityFromCreateDto(CREATE_DTO createDto);

    List<DTO> toDtoList(List<ENTITY> entities);

    @Mapping(target = "id", ignore = true)
    List<ENTITY> toEntityListFromCreateDtos(List<CREATE_DTO> createDtos);

    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    void updateEntityFromDto(UPDATE_DTO updateDto, @MappingTarget ENTITY entity);
}