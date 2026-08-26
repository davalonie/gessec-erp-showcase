package com.gessec.backend.modules.patrulla.dto;

import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Positive;
import lombok.Data;

import java.util.List;

@Data
public class PatrullaCreateDto {

    @NotNull(message = "El vehículo es obligatorio")
    private Long vehiculoId;

    @NotNull(message = "El turno es obligatorio")
    private Long turnoId;

    @NotNull(message = "La urbanización es obligatoria")
    private Long urbanizacionId;

    @NotNull(message = "El vigilante jefe es obligatorio")
    private Long vigilanteJefeId;

    // Resto de vigilantes (opcional).
    private List<@NotNull @Positive Long> vigilanteIds;

    private Double latitud;

    private Double longitud;

}
