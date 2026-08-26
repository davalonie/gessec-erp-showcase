package com.gessec.backend.modules.urbanizacion.dto;

import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class UrbanizacionDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private String nombre;

}
