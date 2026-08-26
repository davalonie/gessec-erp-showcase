package com.gessec.backend.modules.urbanizacion.service;

import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionCreateDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;


public interface UrbanizacionService
        extends ServiceInterface<UrbanizacionEntity, UrbanizacionDto, UrbanizacionCreateDto, UrbanizacionUpdateDto, Long> {
}
