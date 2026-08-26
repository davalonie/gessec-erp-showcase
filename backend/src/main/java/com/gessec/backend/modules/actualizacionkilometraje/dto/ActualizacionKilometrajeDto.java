package com.gessec.backend.modules.actualizacionkilometraje.dto;

import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class ActualizacionKilometrajeDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private TurnoDto turno;

    private Integer kilometros;

    private LocalDateTime momento;

    private Boolean incidencia;

}
