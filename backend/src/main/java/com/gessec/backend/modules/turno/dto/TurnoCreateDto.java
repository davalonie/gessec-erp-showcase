package com.gessec.backend.modules.turno.dto;

import com.gessec.backend.modules.turno.domain.TipoTurno;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.PositiveOrZero;
import lombok.Data;

import java.time.LocalDate;
import java.time.LocalTime;

@Data
public class TurnoCreateDto {

    @NotNull(message = "La fecha de inicio es obligatoria")
    private LocalDate fechaInicio;

    @NotNull(message = "La hora de inicio es obligatoria")
    private LocalTime horaInicio;

    @NotNull(message = "La hora de fin es obligatoria")
    private LocalTime horaFin;

    @NotNull(message = "El tipo de turno es obligatorio")
    private TipoTurno tipoDeTurno;

    @PositiveOrZero(message = "La cantidad de actualizaciones no puede ser negativa")
    private Integer cantidadActualizacionesKm;

}
