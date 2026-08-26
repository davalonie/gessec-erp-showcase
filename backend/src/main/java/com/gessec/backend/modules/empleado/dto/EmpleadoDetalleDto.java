package com.gessec.backend.modules.empleado.dto;

import java.time.LocalDate;
import java.util.List;

public record EmpleadoDetalleDto(
        List<DisponibilidadDetalleDto> disponibilidades,
        List<HabilitacionDetalleDto> habilitaciones
) {
    public record DisponibilidadDetalleDto(
            long id, String tipoDisponibilidad, LocalDate fechaInicio,
            LocalDate fechaFin, boolean aprobada) { }

    public record HabilitacionDetalleDto(
            long id, LocalDate fechaObtencion, LocalDate fechaCaducidad,
            String categoriaProfesional) { }
}
