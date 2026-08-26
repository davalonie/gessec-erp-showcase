package com.gessec.backend.modules.urbanizacion.dto;

import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.Data;

@Data
public class UrbanizacionUpdateDto {

    @Pattern(regexp = ".*\\S.*", message = "El nombre no puede estar vacío")
    @Size(max = 255, message = "El nombre no puede superar los 255 caracteres")
    private String nombre;

}
