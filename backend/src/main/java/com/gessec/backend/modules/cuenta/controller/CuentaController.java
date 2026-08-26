package com.gessec.backend.modules.cuenta.controller;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.dto.CuentaCreateDto;
import com.gessec.backend.modules.cuenta.dto.CuentaDto;
import com.gessec.backend.modules.cuenta.dto.CuentaUpdateDto;
import com.gessec.backend.modules.cuenta.service.CuentaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/cuentas")
public class CuentaController
        extends AbstractController<CuentaEntity, CuentaDto, CuentaCreateDto, CuentaUpdateDto, Long> {

    public CuentaController(CuentaService service) {
        super(service);
    }

}
