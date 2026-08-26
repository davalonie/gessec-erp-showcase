package com.gessec.backend.modules.informe.controller;

import com.gessec.backend.modules.informe.service.InformeService;
import io.swagger.v3.oas.annotations.Operation;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;
import com.gessec.backend.modules.informe.dto.InformeDtos;

@RestController
@RequestMapping("/api/v1/informes")
@RequiredArgsConstructor
public class InformeController {

    private final InformeService informeService;

    @Operation(summary = "Listar informes", description = "Devuelve los informes PDF generados por el servicio de informes.")
    @GetMapping
    public ResponseEntity<InformeDtos.Listado> listar() {
        return informeService.listar();
    }

    @Operation(summary = "Generar un informe semanal", description = "Genera un informe para el intervalo indicado o para la semana seleccionada.")
    @PostMapping("/semanal")
    public ResponseEntity<InformeDtos.Trabajo> generarSemanal(
            @RequestParam(required = false) String desde,
            @RequestParam(required = false) String hasta,
            @RequestParam(defaultValue = "actual") String semana) {
        return informeService.generar(desde, hasta, semana);
    }

    @Operation(summary = "Descargar un informe", description = "Descarga el archivo PDF identificado por su nombre.")
    @GetMapping("/descargar/{filename}")
    public ResponseEntity<byte[]> descargar(@PathVariable String filename) {
        return informeService.descargar(filename);
    }

    @GetMapping("/trabajos/{jobId}")
    public ResponseEntity<InformeDtos.Trabajo> consultarTrabajo(@PathVariable String jobId) {
        return informeService.consultarTrabajo(jobId);
    }
}
