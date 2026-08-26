package com.gessec.backend.modules.actualizacionkilometraje.dto;

import jakarta.validation.constraints.PositiveOrZero;
import lombok.Data;

import java.time.LocalDateTime;

@Data
public class ActualizacionKilometrajeUpdateDto {

    private Long turnoId;

    @PositiveOrZero(message = "Los kilómetros no pueden ser negativos")
    private Integer kilometros;

    private LocalDateTime momento;

    private Boolean incidencia;

}
