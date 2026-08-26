package com.gessec.backend.modules.actualizacionkilometraje.controller;

import com.gessec.backend.modules.actualizacionkilometraje.domain.ActualizacionKilometrajeEntity;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeCreateDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeDto;
import com.gessec.backend.modules.actualizacionkilometraje.dto.ActualizacionKilometrajeUpdateDto;
import com.gessec.backend.modules.actualizacionkilometraje.service.ActualizacionKilometrajeService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/actualizaciones-kilometraje")
public class ActualizacionKilometrajeController
        extends AbstractController<ActualizacionKilometrajeEntity, ActualizacionKilometrajeDto,
        ActualizacionKilometrajeCreateDto, ActualizacionKilometrajeUpdateDto, Long> {

    public ActualizacionKilometrajeController(ActualizacionKilometrajeService service) {
        super(service);
    }

}
