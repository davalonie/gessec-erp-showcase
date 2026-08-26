package com.gessec.backend.modules.incidencia.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Size;

public record CancelarIncidenciaDto(
        @NotBlank @Size(max = 500) String motivo) { }
