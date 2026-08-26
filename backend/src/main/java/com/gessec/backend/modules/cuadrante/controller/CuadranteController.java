package com.gessec.backend.modules.cuadrante.controller;

import com.gessec.backend.modules.cuadrante.service.CuadranteService;
import io.swagger.v3.oas.annotations.Operation;
import lombok.RequiredArgsConstructor;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.format.annotation.DateTimeFormat;
import java.time.LocalDate;
import java.time.Clock;
import tools.jackson.databind.JsonNode;

@RestController
@RequestMapping("/api/v1/cuadrante")
@RequiredArgsConstructor
public class CuadranteController {

    private final CuadranteService cuadranteService;
    private final Clock clock;

    @Operation(
            summary = "Obtener los datos del cuadrante",
            description = "Devuelve urbanizaciones, patrullas, turnos y contratos agrupados en una única respuesta."
    )
    @GetMapping
    public JsonNode obtener(
            @RequestParam(required = false) @DateTimeFormat(iso = DateTimeFormat.ISO.DATE) LocalDate fecha) {
        return cuadranteService.obtener(fecha == null ? LocalDate.now(clock) : fecha);
    }

    @GetMapping("/semana")
    public JsonNode obtenerSemana(
            @RequestParam @DateTimeFormat(iso = DateTimeFormat.ISO.DATE) LocalDate fechaInicio) {
        return cuadranteService.obtenerSemana(fechaInicio);
    }
}
