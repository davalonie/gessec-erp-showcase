package com.gessec.backend.modules.zona.dto.zona;

import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public abstract class ZonaDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private UrbanizacionDto urbanizacion;

}
