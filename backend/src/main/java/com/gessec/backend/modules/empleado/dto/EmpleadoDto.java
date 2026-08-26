package com.gessec.backend.modules.empleado.dto;

import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import jakarta.persistence.Column;
import jakarta.persistence.EnumType;
import jakarta.persistence.Enumerated;
import lombok.Data;

import java.time.LocalDate;

@Data
public class EmpleadoDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private String nif;

    private String nombre;

    private String apellidos;

    private String telefono;

    private String domicilio;

    private LocalDate fechaAltaEmpresa;

    private TipoEmpleado tipoEmpleado;
}
