package com.gessec.backend.modules.centrooperativo.dto;

import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.PositiveOrZero;
import jakarta.validation.constraints.Size;
import jakarta.validation.constraints.Positive;

public record IncidenciaTelefonoRequest(
        @NotBlank @Pattern(regexp = "[+0-9() .-]{6,20}") String telefono,
        @NotNull TipoIncidencia tipo,
        TipoPrioridad prioridad,
        @Size(max = 250) String descripcion,
        @PositiveOrZero Integer duracion,
        @Positive Long zonaId,
        @Size(max = 120) String notificante
) {}
