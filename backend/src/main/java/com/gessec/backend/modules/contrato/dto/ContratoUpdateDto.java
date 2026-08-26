package com.gessec.backend.modules.contrato.dto;

import jakarta.validation.constraints.AssertTrue;
import jakarta.validation.constraints.PositiveOrZero;
import lombok.Data;

import java.time.LocalDate;

@Data
public class ContratoUpdateDto {

    @PositiveOrZero(message = "El número mínimo de patrullas no puede ser negativo")
    private Integer numMinPatrullasSemanales;

    @PositiveOrZero(message = "El tiempo de respuesta no puede ser negativo")
    private Integer tiempoRespuesta;

    @PositiveOrZero(message = "La penalización económica no puede ser negativa")
    private Double penalizacionEconomica;

    private LocalDate fechaContratacion;

    private LocalDate fechaFin;

    private Long urbanizacionId;

    @AssertTrue(message = "El contrato debe durar al menos 3 meses y usar fechas entre los años 2000 y 2100")
    public boolean isRangoFechasValido() {
        return fechaContratacion == null || fechaFin == null
                || (fechaContratacion.getYear() >= 2000 && fechaFin.getYear() <= 2100
                && !fechaFin.isBefore(fechaContratacion.plusMonths(3)));
    }

}
