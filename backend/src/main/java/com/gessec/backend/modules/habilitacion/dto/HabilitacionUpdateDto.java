package com.gessec.backend.modules.habilitacion.dto;

import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.AssertTrue;
import jakarta.validation.constraints.Size;
import lombok.Data;

import java.time.LocalDate;

@Data
public class HabilitacionUpdateDto {

    private LocalDate fechaObtencion;

    private LocalDate fechaCaducidad;

    @Pattern(regexp = ".*\\S.*", message = "La categoría profesional no puede estar vacía")
    @Size(max = 50, message = "La categoría profesional no puede superar los 50 caracteres")
    private String categoriaProfesional;

    private Long empleadoId;

    @AssertTrue(message = "La fecha de caducidad no puede ser anterior a la fecha de obtención")
    public boolean isRangoFechasValido() {
        return fechaObtencion == null || fechaCaducidad == null || !fechaCaducidad.isBefore(fechaObtencion);
    }

}
