package com.gessec.backend.modules.llamada.dto;

import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.PositiveOrZero;
import jakarta.validation.constraints.Size;
import lombok.Data;

import java.time.LocalDateTime;

@Data
public class LlamadaUpdateDto {

    private LocalDateTime momento;

    private Long operadorId;

    @Pattern(regexp = ".*\\S.*", message = "El teléfono no puede estar vacío")
    @Pattern(regexp = "[+0-9() .-]{6,20}", message = "El teléfono no tiene un formato válido")
    private String telefono;

    @Size(max = 250, message = "La descripción no puede superar los 250 caracteres")
    private String descripcion;

    @PositiveOrZero(message = "La duración no puede ser negativa")
    private Integer duracion;

}
