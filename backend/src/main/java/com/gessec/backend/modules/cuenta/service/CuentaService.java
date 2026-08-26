package com.gessec.backend.modules.cuenta.service;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.dto.CuentaCreateDto;
import com.gessec.backend.modules.cuenta.dto.CuentaDto;
import com.gessec.backend.modules.cuenta.dto.CuentaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface CuentaService
        extends ServiceInterface<CuentaEntity, CuentaDto, CuentaCreateDto, CuentaUpdateDto, Long> {
}
