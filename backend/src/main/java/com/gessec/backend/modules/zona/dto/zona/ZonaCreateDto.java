package com.gessec.backend.modules.zona.dto.zona;

import jakarta.validation.constraints.NotNull;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public abstract class ZonaCreateDto {

    @NotNull(message = "La urbanización es obligatoria")
    private Long urbanizacionId;

}
