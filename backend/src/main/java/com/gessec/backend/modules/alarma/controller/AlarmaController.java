package com.gessec.backend.modules.alarma.controller;

import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.dto.AlarmaCreateDto;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.dto.AlarmaUpdateDto;
import com.gessec.backend.modules.alarma.service.AlarmaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/alarmas")
public class AlarmaController
        extends AbstractController<AlarmaEntity, AlarmaDto, AlarmaCreateDto, AlarmaUpdateDto, Long> {

    public AlarmaController(AlarmaService alarmaService) {
        super(alarmaService);
    }

}