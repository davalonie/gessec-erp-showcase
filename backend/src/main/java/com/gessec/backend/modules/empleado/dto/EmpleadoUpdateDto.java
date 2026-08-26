package com.gessec.backend.modules.empleado.dto;

import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.Data;
import com.gessec.backend.shared.validation.DniNie;

@Data
public class EmpleadoUpdateDto {

    @Pattern(regexp = ".*\\S.*", message = "El NIF no puede estar vacío")
    @DniNie
    private String nif;

    @Pattern(regexp = ".*\\S.*", message = "El nombre no puede estar vacío")
    @Size(max = 30, message = "El nombre no puede superar los 30 caracteres")
    private String nombre;

    @Pattern(regexp = ".*\\S.*", message = "Los apellidos no pueden estar vacíos")
    @Size(max = 50, message = "Los apellidos no pueden superar los 50 caracteres")
    private String apellidos;

    @Pattern(regexp = ".*\\S.*", message = "El teléfono no puede estar vacío")
    @Pattern(regexp = "[+0-9() .-]{6,30}", message = "El teléfono no tiene un formato válido")
    private String telefono;

    @Pattern(regexp = ".*\\S.*", message = "El domicilio no puede estar vacío")
    @Size(max = 100, message = "El domicilio no puede superar los 100 caracteres")
    private String domicilio;

    private TipoEmpleado tipoEmpleado;

}
