package com.gessec.backend.modules.centrooperativo.controller;

import com.gessec.backend.modules.centrooperativo.dto.IncidenciaTelefonoRequest;
import com.gessec.backend.modules.centrooperativo.dto.IncidenciaTelefonoResponse;
import com.gessec.backend.modules.centrooperativo.dto.ResidenteTelefonoDto;
import com.gessec.backend.modules.centrooperativo.service.CentroOperativoService;
import io.swagger.v3.oas.annotations.Operation;
import jakarta.validation.Valid;
import lombok.RequiredArgsConstructor;
import org.springframework.security.core.Authentication;
import org.springframework.web.bind.annotation.*;
import tools.jackson.databind.JsonNode;

@RestController
@RequestMapping("/api/v1/centro-operativo")
@RequiredArgsConstructor
public class CentroOperativoController {
    private final CentroOperativoService service;

    @GetMapping
    @Operation(summary = "Obtiene en una única consulta el estado completo del centro operativo")
    public JsonNode resumen() {
        return service.resumen();
    }

    @GetMapping("/residente")
    @Operation(summary = "Busca un residente por su número de teléfono")
    public ResidenteTelefonoDto buscarResidente(@RequestParam String telefono) {
        return service.buscarResidente(telefono);
    }

    @PostMapping("/incidencias")
    @Operation(summary = "Registra una llamada y crea su incidencia para el residente localizado")
    public IncidenciaTelefonoResponse registrarIncidencia(
            @Valid @RequestBody IncidenciaTelefonoRequest request, Authentication authentication) {
        return service.registrarIncidencia(request, authentication);
    }
}
