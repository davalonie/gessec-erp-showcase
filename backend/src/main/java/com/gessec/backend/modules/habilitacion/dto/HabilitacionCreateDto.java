package com.gessec.backend.modules.habilitacion.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.AssertTrue;
import jakarta.validation.constraints.Size;
import lombok.Data;

import java.time.LocalDate;

@Data
public class HabilitacionCreateDto {

    @NotNull(message = "La fecha de obtenciom es obligatoria")
    private LocalDate fechaObtencion;

    @NotNull(message = "La fecha de caducidad es obligatoria")
    private LocalDate fechaCaducidad;

    @NotBlank(message = "La categoría profesional es obligatoria")
    @Size(max = 50, message = "La categoría profesional no puede superar los 50 caracteres")
    private String categoriaProfesional;

    @NotNull(message = "El empleado es obligatorio")
    private Long empleadoId;

    @AssertTrue(message = "La fecha de caducidad no puede ser anterior a la fecha de obtención")
    public boolean isRangoFechasValido() {
        return fechaObtencion == null || fechaCaducidad == null || !fechaCaducidad.isBefore(fechaObtencion);
    }

}
