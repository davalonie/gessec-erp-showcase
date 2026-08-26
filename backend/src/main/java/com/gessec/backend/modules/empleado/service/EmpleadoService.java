package com.gessec.backend.modules.empleado.service;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.dto.EmpleadoCreateDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface EmpleadoService
        extends ServiceInterface<EmpleadoEntity, EmpleadoDto, EmpleadoCreateDto, EmpleadoUpdateDto, Long> {
}
