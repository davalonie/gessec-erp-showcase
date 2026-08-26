package com.gessec.backend.modules.zona.controller;

import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunCreateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunUpdateDto;
import com.gessec.backend.modules.zona.service.ZonaComunService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/zonas-comunes")
public class ZonaComunController
        extends AbstractController<ZonaComunEntity, ZonaComunDto, ZonaComunCreateDto, ZonaComunUpdateDto, Long> {

    public ZonaComunController(ZonaComunService service) {
        super(service);
    }

}
