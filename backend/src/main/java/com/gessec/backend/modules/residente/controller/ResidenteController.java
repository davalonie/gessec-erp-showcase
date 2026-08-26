package com.gessec.backend.modules.residente.controller;

import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.dto.ResidenteCreateDto;
import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.residente.dto.ResidenteUpdateDto;
import com.gessec.backend.modules.residente.service.ResidenteService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/residentes")
public class ResidenteController
        extends AbstractController <ResidenteEntity, ResidenteDto, ResidenteCreateDto, ResidenteUpdateDto, Long> {

    public ResidenteController(ResidenteService service) {
        super(service);
    }
}
