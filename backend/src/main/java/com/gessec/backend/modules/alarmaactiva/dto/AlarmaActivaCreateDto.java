package com.gessec.backend.modules.alarmaactiva.dto;

import jakarta.validation.constraints.NotNull;
import lombok.*;

@Data
@Builder
public class AlarmaActivaCreateDto {

    @NotNull(message = "La alarma es obligatoria")
    private Long alarmaId;

}
