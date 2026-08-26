package com.gessec.backend.modules.incidencia.controller;

import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.dto.IncidenciaCreateDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaUpdateDto;
import com.gessec.backend.modules.incidencia.dto.ResolverIncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.AsignarPatrullaDto;
import com.gessec.backend.modules.incidencia.dto.CambiarPrioridadDto;
import com.gessec.backend.modules.incidencia.dto.CancelarIncidenciaDto;
import com.gessec.backend.modules.incidencia.service.IncidenciaService;
import jakarta.validation.Valid;
import java.security.Principal;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/incidencias")
public class IncidenciaController
        extends AbstractController <IncidenciaEntity, IncidenciaDto, IncidenciaCreateDto, IncidenciaUpdateDto, Long> {

    private final IncidenciaService incidenciaService;

    public IncidenciaController(IncidenciaService service) {
        super(service);
        this.incidenciaService = service;
    }

    @PostMapping("/{id}/llegada")
    public ResponseEntity<IncidenciaDto> registrarLlegada(@PathVariable Long id) {
        return ResponseEntity.ok(incidenciaService.registrarLlegada(id));
    }

    @PostMapping("/{id}/resolver")
    public ResponseEntity<IncidenciaDto> resolver(@PathVariable Long id,
            @Valid @RequestBody ResolverIncidenciaDto comando, Principal principal) {
        return ResponseEntity.ok(incidenciaService.resolver(id, comando, principal.getName()));
    }

    @PostMapping("/{id}/asignar-patrulla")
    public ResponseEntity<IncidenciaDto> asignarPatrulla(@PathVariable Long id,
            @Valid @RequestBody AsignarPatrullaDto comando) {
        return ResponseEntity.ok(incidenciaService.asignarPatrulla(id, comando.patrullaId()));
    }

    @PostMapping("/{id}/prioridad")
    public ResponseEntity<IncidenciaDto> cambiarPrioridad(@PathVariable Long id,
            @Valid @RequestBody CambiarPrioridadDto comando) {
        return ResponseEntity.ok(incidenciaService.cambiarPrioridad(id, comando.prioridad()));
    }

    @PostMapping("/{id}/cancelar")
    public ResponseEntity<IncidenciaDto> cancelar(@PathVariable Long id,
            @Valid @RequestBody CancelarIncidenciaDto comando, Principal principal) {
        return ResponseEntity.ok(incidenciaService.cancelar(id, comando.motivo(), principal.getName()));
    }

    @PostMapping("/{id}/reabrir")
    public ResponseEntity<IncidenciaDto> reabrir(@PathVariable Long id) {
        return ResponseEntity.ok(incidenciaService.reabrir(id));
    }
}
