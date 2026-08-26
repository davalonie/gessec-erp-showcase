package com.gessec.backend.modules.zona.controller;

import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.service.ZonaService;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

/**
 * Solo lectura polimórfica de zonas (residencias y zonas comunes mezcladas).
 * El CRUD tipado vive en {@code /residencias} y {@code /zonas-comunes}.
 */
@RestController
@RequestMapping("/api/v1/zonas")
public class ZonaController {

    private final ZonaService zonaService;

    public ZonaController(ZonaService zonaService) {
        this.zonaService = zonaService;
    }

    @GetMapping
    public List<ZonaDto> readAll() {
        return zonaService.getAll();
    }

    @GetMapping("/{id}")
    public ZonaDto readOneById(@PathVariable Long id) {
        return zonaService.getOneById(id);
    }

}
