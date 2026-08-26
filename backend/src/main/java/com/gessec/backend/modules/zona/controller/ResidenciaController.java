package com.gessec.backend.modules.zona.controller;

import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaCreateDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaUpdateDto;
import com.gessec.backend.modules.zona.service.ResidenciaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/residencias")
public class ResidenciaController
        extends AbstractController<ResidenciaEntity, ResidenciaDto, ResidenciaCreateDto, ResidenciaUpdateDto, Long> {

    public ResidenciaController(ResidenciaService service) {
        super(service);
    }

}
