package com.gessec.backend.modules.disponibilidad.dto;

import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.AssertTrue;
import lombok.Data;

import java.time.LocalDate;

@Data
public class DisponibilidadCreateDto {

    @NotNull(message = "El tipo de disponibilidad es obligatorio")
    private TipoDisponibilidad tipoDisponibilidad;

    @NotNull(message = "La fecha de inicio es obligatoria")

    private LocalDate fechaInicio;

    private LocalDate fechaFin;

    @NotNull(message = "Indicar si fue aprobada es obligatorio")
    private Boolean aprobada;

    @NotNull(message = "El empleado es obligatorio")
    private Long empleadoId;

    @AssertTrue(message = "La fecha de fin no puede ser anterior a la fecha de inicio")
    public boolean isRangoFechasValido() {
        return fechaInicio == null || fechaFin == null || !fechaFin.isBefore(fechaInicio);
    }

}
