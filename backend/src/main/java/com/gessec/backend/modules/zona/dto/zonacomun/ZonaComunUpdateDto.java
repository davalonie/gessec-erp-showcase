package com.gessec.backend.modules.zona.dto.zonacomun;

import com.gessec.backend.modules.zona.dto.zona.ZonaUpdateDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import jakarta.validation.constraints.Size;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class ZonaComunUpdateDto
        extends ZonaUpdateDto {

    @Size(max = 250, message = "La descripción no puede superar los 250 caracteres")
    private String descripcion;


}
