package com.gessec.backend.modules.habilitacion.controller;

import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionCreateDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionDto;
import com.gessec.backend.modules.habilitacion.dto.HabilitacionUpdateDto;
import com.gessec.backend.modules.habilitacion.service.HabilitacionService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;
import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;
import org.springframework.validation.annotation.Validated;

import java.util.List;

@RestController
@RequestMapping("/api/v1/habilitaciones")
@Validated
public class HabilitacionController
        extends AbstractController <HabilitacionEntity, HabilitacionDto, HabilitacionCreateDto, HabilitacionUpdateDto, Long> {

    public HabilitacionController(HabilitacionService service) {
        super(service);
        this.habilitacionService = service;
    }

    private final HabilitacionService habilitacionService;

    @GetMapping("/proximas-caducar")
    public List<HabilitacionDto> getProximasACaducar(
            @RequestParam(defaultValue = "30") @Min(1) @Max(365) int dias) {
        return habilitacionService.getProximasACaducar(dias);
    }
}
