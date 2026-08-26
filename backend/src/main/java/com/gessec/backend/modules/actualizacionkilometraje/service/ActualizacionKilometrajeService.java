package com.gessec.backend.modules.actualizacionkilometraje.service;

import com.gessec.backend.modules.actualizacionkilometraje.domain.ActualizacionKilometrajeEntity;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeCreateDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface ActualizacionKilometrajeService
        extends ServiceInterface<ActualizacionKilometrajeEntity, ActualizacionKilometrajeDto,
        ActualizacionKilometrajeCreateDto, ActualizacionKilometrajeUpdateDto, Long> {

    List<ActualizacionKilometrajeDto> getByTurno(Long turnoId);

}
