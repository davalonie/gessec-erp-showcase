package com.gessec.backend.modules.incidencia.dto;

import com.gessec.backend.modules.incidencia.domain.OrigenResolucion;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Size;

public record ResolverIncidenciaDto(
        @NotBlank(message = "El informe de resolución es obligatorio")
        @Size(max = 2000, message = "El informe de resolución no puede superar los 2000 caracteres")
        String informeResolucion,
        @NotNull(message = "El origen de la resolución es obligatorio")
        OrigenResolucion origen) {
}
