package com.gessec.backend.modules.habilitacion.dto;

import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

import java.time.LocalDate;

@Data
public class HabilitacionDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private LocalDate fechaObtencion;

    private LocalDate fechaCaducidad;

    private String categoriaProfesional;

    private EmpleadoDto empleado;

}
