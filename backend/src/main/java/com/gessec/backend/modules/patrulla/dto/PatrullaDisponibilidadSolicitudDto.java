package com.gessec.backend.modules.patrulla.dto;

import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.PositiveOrZero;
import java.time.LocalDate;
import java.time.LocalTime;

public record PatrullaDisponibilidadSolicitudDto(
        @PositiveOrZero int indice,
        @NotNull LocalDate fecha,
        @NotNull LocalTime horaInicio,
        @NotNull LocalTime horaFin) { }
