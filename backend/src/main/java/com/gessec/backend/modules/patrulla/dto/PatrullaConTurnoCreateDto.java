package com.gessec.backend.modules.patrulla.dto;

import com.gessec.backend.modules.turno.domain.TipoTurno;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Positive;

import java.time.LocalDate;
import java.util.List;

/** Alta atómica usada por el formulario Nueva patrulla. */
public record PatrullaConTurnoCreateDto(
        @NotNull LocalDate fechaInicio,
        @NotNull TipoTurno tipoDeTurno,
        @NotNull @Positive Long vehiculoId,
        @NotNull @Positive Long urbanizacionId,
        @NotNull @Positive Long vigilanteJefeId,
        List<@NotNull @Positive Long> vigilanteIds,
        Double latitud,
        Double longitud) {
}
