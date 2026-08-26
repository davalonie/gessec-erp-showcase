package com.gessec.backend.modules.cuenta.dto;

import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

@Data
public class CuentaDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private String username;

    private Boolean activa;

    private Boolean cambiarContraseña;

    private Rol authority;

    private EmpleadoDto empleado;

}
