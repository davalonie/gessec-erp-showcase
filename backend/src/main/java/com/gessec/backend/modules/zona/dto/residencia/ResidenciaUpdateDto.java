package com.gessec.backend.modules.zona.dto.residencia;

import com.gessec.backend.modules.zona.dto.zona.ZonaUpdateDto;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Size;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class ResidenciaUpdateDto
        extends ZonaUpdateDto {

    @Pattern(regexp = ".*\\S.*", message = "La dirección no puede estar vacía")
    @Size(max = 100, message = "La dirección no puede superar los 100 caracteres")
    private String direccion;

}
