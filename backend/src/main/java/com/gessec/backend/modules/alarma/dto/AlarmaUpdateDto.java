package com.gessec.backend.modules.alarma.dto;

import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import jakarta.validation.constraints.DecimalMax;
import jakarta.validation.constraints.DecimalMin;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class AlarmaUpdateDto {

    private Long zonaId;

    private TipoAlarma tipo;

    private Boolean activacionManual;

    private Boolean activa;

    @DecimalMin(value = "-90.0", message = "La latitud no puede ser menor que -90")
    @DecimalMax(value = "90.0", message = "La latitud no puede ser mayor que 90")
    private Double latitud;

    @DecimalMin(value = "-180.0", message = "La longitud no puede ser menor que -180")
    @DecimalMax(value = "180.0", message = "La longitud no puede ser mayor que 180")
    private Double longitud;
}