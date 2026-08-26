package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.modules.zona.dto.zona.ZonaCreateDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface ZonaService
        extends ServiceInterface<ZonaEntity, ZonaDto, ZonaCreateDto, ZonaUpdateDto, Long> {

    List<ZonaDto> getZonasAsociatedWithUrbanizacion(Long id);

}
