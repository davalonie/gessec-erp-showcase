package com.gessec.backend.modules.llamada.service;

import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.dto.LlamadaCreateDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface LlamadaService
        extends ServiceInterface<LlamadaEntity, LlamadaDto, LlamadaCreateDto, LlamadaUpdateDto, Long> {
}
