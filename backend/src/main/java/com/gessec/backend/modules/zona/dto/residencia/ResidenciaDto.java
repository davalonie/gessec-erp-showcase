package com.gessec.backend.modules.zona.dto.residencia;

import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class ResidenciaDto
        extends ZonaDto {

    private String direccion;

}
