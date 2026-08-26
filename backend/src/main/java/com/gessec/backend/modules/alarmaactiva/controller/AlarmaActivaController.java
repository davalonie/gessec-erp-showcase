package com.gessec.backend.modules.alarmaactiva.controller;


import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaUpdateDto;
import com.gessec.backend.modules.alarmaactiva.service.AlarmaActivaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

@RestController
@RequestMapping("/api/v1/alarmas_activas")
public class AlarmaActivaController
        extends AbstractController<AlarmaActivaEntity, AlarmaActivaDto, AlarmaActivaCreateDto, AlarmaActivaUpdateDto, Long> {

    private final AlarmaActivaService alarmaActivaService;

    public AlarmaActivaController(AlarmaActivaService alarmaActivaService){
        super(alarmaActivaService);
        this.alarmaActivaService = alarmaActivaService;
    }

    @GetMapping("/alarma/{alarmaId}")
    public ResponseEntity<List<AlarmaActivaDto>> getByAlarma(@PathVariable Long alarmaId) {
        return ResponseEntity.ok(alarmaActivaService.getByAlarma(alarmaId));
    }

}