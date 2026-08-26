package com.gessec.backend.modules.alarma.dto;

import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class AlarmaDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private ZonaDto zona;

    private TipoAlarma tipo;

    private Boolean activacionManual;

    private Boolean activa;

    private Double latitud;

    private Double longitud;

}
