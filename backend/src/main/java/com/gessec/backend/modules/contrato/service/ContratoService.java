package com.gessec.backend.modules.contrato.service;

import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import com.gessec.backend.modules.contrato.dto.ContratoCreateDto;
import com.gessec.backend.modules.contrato.dto.ContratoDto;
import com.gessec.backend.modules.contrato.dto.ContratoUpdateDto;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

import java.util.List;

public interface ContratoService
        extends ServiceInterface<ContratoEntity, ContratoDto, ContratoCreateDto, ContratoUpdateDto, Long> {

    List<ContratoDto> getContratosAsociatedWithUrbanizacion(Long id);

}
