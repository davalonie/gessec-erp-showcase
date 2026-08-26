package com.gessec.backend.modules.actualizacionkilometraje.dto;

import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.PositiveOrZero;
import lombok.Data;

import java.time.LocalDateTime;

@Data
public class ActualizacionKilometrajeCreateDto {

    @NotNull(message = "El turno es obligatorio")
    private Long turnoId;

    @NotNull(message = "Los kilómetros son obligatorios")
    @PositiveOrZero(message = "Los kilómetros no pueden ser negativos")
    private Integer kilometros;

    private LocalDateTime momento;

    private Boolean incidencia;

}
