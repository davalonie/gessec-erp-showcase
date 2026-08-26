package com.gessec.backend.modules.cuenta.dto;

import com.gessec.backend.modules.cuenta.domain.Rol;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.Data;

@Data
public class CuentaUpdateDto {

    @Pattern(regexp = ".*\\S.*", message = "El usuario no puede estar vacío")
    @Size(max = 30, message = "El usuario no puede superar los 30 caracteres")
    private String username;

    @Pattern(regexp = ".*\\S.*", message = "La contraseña no puede estar vacía")
    @Size(min = 8, max = 72, message = "La contraseña debe tener entre 8 y 72 caracteres")
    private String password;

    private Boolean activa;

    private Rol authority;

    private Long empleadoId;
}
