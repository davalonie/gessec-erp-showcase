package com.gessec.backend.modules.residente.service;

import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.dto.ResidenteCreateDto;
import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.residente.dto.ResidenteUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface ResidenteService
        extends ServiceInterface<ResidenteEntity, ResidenteDto, ResidenteCreateDto, ResidenteUpdateDto, Long> {
}
