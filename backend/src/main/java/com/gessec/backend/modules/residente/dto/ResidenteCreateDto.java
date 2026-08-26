package com.gessec.backend.modules.residente.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.Data;
import com.gessec.backend.shared.validation.DniNie;

@Data
public class ResidenteCreateDto {

    @NotBlank(message = "El NIF es obligatorio")
    @DniNie
    private String nif;

    @NotBlank(message = "El nombre es obligatorio")
    @Size(max = 30, message = "El nombre no puede superar los 30 caracteres")
    private String nombre;

    @NotBlank(message = "Los apellidos son obligatorios")
    @Size(max = 50, message = "Los apellidos no pueden superar los 50 caracteres")
    private String apellidos;

    @NotBlank(message = "El teléfono es obligatorio")
    @Pattern(regexp = "[+0-9() .-]{6,30}", message = "El teléfono no tiene un formato válido")
    private String telefono;

    @NotNull(message = "La residencia es obligatoria")
    private Long residenciaId;

}
