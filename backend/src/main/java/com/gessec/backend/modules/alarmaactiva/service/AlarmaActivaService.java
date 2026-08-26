package com.gessec.backend.modules.alarmaactiva.service;

import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface AlarmaActivaService
        extends ServiceInterface<AlarmaActivaEntity, AlarmaActivaDto, AlarmaActivaCreateDto, AlarmaActivaUpdateDto, Long> {

    List<AlarmaActivaDto> getByAlarma(Long alarmaId);
}
