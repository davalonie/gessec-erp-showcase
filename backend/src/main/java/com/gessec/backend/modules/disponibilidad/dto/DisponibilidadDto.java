package com.gessec.backend.modules.disponibilidad.dto;

import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

import java.time.LocalDate;

@Data
public class DisponibilidadDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private TipoDisponibilidad tipoDisponibilidad;

    private LocalDate fechaInicio;

    private LocalDate fechaFin;

    private Boolean aprobada;

    // EmpleadoDto (no la entidad) para evitar el ciclo empleado↔cuenta al serializar.
    private EmpleadoDto empleado;

}
