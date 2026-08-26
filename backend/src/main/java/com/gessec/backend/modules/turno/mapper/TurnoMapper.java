package com.gessec.backend.modules.turno.mapper;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.dto.TurnoCreateDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.turno.dto.TurnoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.mapstruct.Mapper;

@Mapper(componentModel = "spring")
public interface TurnoMapper
        extends MapperInterface<TurnoEntity, TurnoDto, TurnoCreateDto, TurnoUpdateDto> {

}
