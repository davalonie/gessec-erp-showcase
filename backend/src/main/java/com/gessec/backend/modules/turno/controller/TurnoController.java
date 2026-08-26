package com.gessec.backend.modules.turno.controller;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.dto.TurnoCreateDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.turno.dto.TurnoUpdateDto;
import com.gessec.backend.modules.turno.service.TurnoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/turnos")
public class TurnoController
        extends AbstractController<TurnoEntity, TurnoDto, TurnoCreateDto, TurnoUpdateDto, Long> {

    public TurnoController(TurnoService turnoService) {
        super(turnoService);
    }

}
