package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunCreateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface ZonaComunService
        extends ServiceInterface<ZonaComunEntity, ZonaComunDto, ZonaComunCreateDto, ZonaComunUpdateDto, Long> {

    List<ZonaComunDto> getByUrbanizacion(Long urbanizacionId);

}
