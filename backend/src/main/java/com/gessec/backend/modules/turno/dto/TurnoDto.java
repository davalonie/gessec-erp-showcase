package com.gessec.backend.modules.turno.dto;

import com.gessec.backend.modules.turno.domain.TipoTurno;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDate;
import java.time.LocalTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class TurnoDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private LocalDate fechaInicio;

    private LocalTime horaInicio;

    private LocalTime horaFin;

    private TipoTurno tipoDeTurno;

    private Integer cantidadActualizacionesKm;

}
