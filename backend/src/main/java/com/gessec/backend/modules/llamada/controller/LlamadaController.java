package com.gessec.backend.modules.llamada.controller;

import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.dto.LlamadaCreateDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaUpdateDto;
import com.gessec.backend.modules.llamada.service.LlamadaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/llamadas")
public class LlamadaController
        extends AbstractController <LlamadaEntity, LlamadaDto, LlamadaCreateDto, LlamadaUpdateDto, Long> {

    public LlamadaController(LlamadaService service) {
        super(service);
    }
}
