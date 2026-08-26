package com.gessec.backend.modules.urbanizacion.controller;


import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionCreateDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionUpdateDto;
import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/v1/urbanizaciones")
public class UrbanizacionController
        extends AbstractController<UrbanizacionEntity, UrbanizacionDto, UrbanizacionCreateDto, UrbanizacionUpdateDto, Long> {

    public UrbanizacionController(UrbanizacionService urbanizacionService){
        super(urbanizacionService);
    }

}
