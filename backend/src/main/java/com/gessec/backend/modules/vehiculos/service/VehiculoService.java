package com.gessec.backend.modules.vehiculos.service;

import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.dto.VehiculoCreateDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;


public interface VehiculoService
        extends ServiceInterface<VehiculoEntity, VehiculoDto, VehiculoCreateDto, VehiculoUpdateDto, Long> {
}
