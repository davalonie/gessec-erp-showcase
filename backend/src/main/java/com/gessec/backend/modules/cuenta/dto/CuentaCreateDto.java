package com.gessec.backend.modules.cuenta.dto;

import com.gessec.backend.modules.cuenta.domain.Rol;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Size;
import lombok.Data;

@Data
public class CuentaCreateDto {

    @NotBlank(message = "El usuario es obligatorio")
    @Size(max = 30, message = "El usuario no puede superar los 30 caracteres")
    private String username;

    @NotBlank(message = "La contraseña es obligatoria")
    @Size(min = 8, max = 72, message = "La contraseña debe tener entre 8 y 72 caracteres")
    private String password;

    @NotNull(message = "El rol es obligatorio")
    private Rol authority;

    private Long empleadoId;

}
