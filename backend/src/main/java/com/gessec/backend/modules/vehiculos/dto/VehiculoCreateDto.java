package com.gessec.backend.modules.vehiculos.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.*;

import java.time.LocalDate;

@Data
public class VehiculoCreateDto {

    @NotBlank(message = "La matrícula es obligatoria")
    @Pattern(regexp = "[A-Za-z0-9-]{4,7}", message = "La matrícula no tiene un formato válido")
    private String matricula;

    private LocalDate fechaMatriculacion;

    @NotBlank(message = "La marca es obligatoria")
    @Size(max = 20, message = "La marca no puede superar los 20 caracteres")
    private String marca;

    @NotBlank(message = "El modelo es obligatorio")
    @Size(max = 20, message = "El modelo no puede superar los 20 caracteres")
    private String modelo;

    @Size(max = 200, message = "Los detalles no pueden superar los 200 caracteres")
    private String detalles;

}
