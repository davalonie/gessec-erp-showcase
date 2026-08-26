package com.gessec.backend.modules.turno.service;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.dto.TurnoCreateDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.turno.dto.TurnoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface TurnoService
        extends ServiceInterface<TurnoEntity, TurnoDto, TurnoCreateDto, TurnoUpdateDto, Long> {
}
