package com.gessec.backend.modules.disponibilidad.dto;

import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import jakarta.validation.constraints.AssertTrue;
import lombok.Data;

import java.time.LocalDate;

@Data
public class DisponibilidadUpdateDto {

    private TipoDisponibilidad tipoDisponibilidad;

    private LocalDate fechaInicio;

    private LocalDate fechaFin;

    private Boolean aprobada;

    private Long empleadoId;

    @AssertTrue(message = "La fecha de fin no puede ser anterior a la fecha de inicio")
    public boolean isRangoFechasValido() {
        return fechaInicio == null || fechaFin == null || !fechaFin.isBefore(fechaInicio);
    }

}
