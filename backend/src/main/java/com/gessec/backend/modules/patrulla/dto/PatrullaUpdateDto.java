package com.gessec.backend.modules.patrulla.dto;

import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Positive;
import lombok.Data;

import java.util.List;

@Data
public class PatrullaUpdateDto {

    private Long vehiculoId;

    private Long turnoId;

    private Long urbanizacionId;

    private Long vigilanteJefeId;

    private List<@NotNull @Positive Long> vigilanteIds;

    private Double latitud;

    private Double longitud;

}
