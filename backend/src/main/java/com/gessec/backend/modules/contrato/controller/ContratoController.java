package com.gessec.backend.modules.contrato.controller;

import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import com.gessec.backend.modules.contrato.dto.ContratoCreateDto;
import com.gessec.backend.modules.contrato.dto.ContratoDto;
import com.gessec.backend.modules.contrato.dto.ContratoUpdateDto;
import com.gessec.backend.modules.contrato.service.ContratoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/contratos")
public class ContratoController
        extends AbstractController <ContratoEntity, ContratoDto, ContratoCreateDto, ContratoUpdateDto, Long> {

    public ContratoController(ContratoService service) {
        super(service);
    }
}
