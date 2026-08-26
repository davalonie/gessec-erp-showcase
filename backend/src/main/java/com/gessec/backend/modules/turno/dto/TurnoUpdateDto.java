package com.gessec.backend.modules.turno.dto;

import com.gessec.backend.modules.turno.domain.TipoTurno;
import jakarta.validation.constraints.PositiveOrZero;
import lombok.Data;

import java.time.LocalDate;
import java.time.LocalTime;

@Data
public class TurnoUpdateDto {

    private LocalDate fechaInicio;

    private LocalTime horaInicio;

    private LocalTime horaFin;

    private TipoTurno tipoDeTurno;

    @PositiveOrZero(message = "La cantidad de actualizaciones no puede ser negativa")
    private Integer cantidadActualizacionesKm;

}
