package com.gessec.backend.modules.disponibilidad.controller;

import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadCreateDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadDto;
import com.gessec.backend.modules.disponibilidad.dto.DisponibilidadUpdateDto;
import com.gessec.backend.modules.disponibilidad.service.DisponibilidadService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/disponibilidades")
public class DisponibilidadController
        extends AbstractController <DisponibilidadEntity, DisponibilidadDto, DisponibilidadCreateDto, DisponibilidadUpdateDto, Long> {

    public DisponibilidadController(DisponibilidadService service) {
        super(service);
    }
}
