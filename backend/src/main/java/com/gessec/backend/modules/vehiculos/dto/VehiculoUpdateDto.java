package com.gessec.backend.modules.vehiculos.dto;

import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.Data;

import java.time.LocalDate;

@Data
public class VehiculoUpdateDto {

    @Pattern(regexp = ".*\\S.*", message = "La matrícula no puede estar vacía")
    @Pattern(regexp = "[A-Za-z0-9-]{4,7}", message = "La matrícula no tiene un formato válido")
    private String matricula;

    private LocalDate fechaMatriculacion;

    @Pattern(regexp = ".*\\S.*", message = "La marca no puede estar vacía")
    @Size(max = 20, message = "La marca no puede superar los 20 caracteres")
    private String marca;

    @Pattern(regexp = ".*\\S.*", message = "El modelo no puede estar vacío")
    @Size(max = 20, message = "El modelo no puede superar los 20 caracteres")
    private String modelo;

    @Size(max = 200, message = "Los detalles no pueden superar los 200 caracteres")
    private String detalles;

}
