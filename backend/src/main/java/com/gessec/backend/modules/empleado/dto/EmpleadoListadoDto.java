package com.gessec.backend.modules.empleado.dto;

import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.empleado.domain.TipoEmpleado;

import java.time.LocalDate;

public record EmpleadoListadoDto(
        Long id,
        String nif,
        String nombre,
        String apellidos,
        String telefono,
        String domicilio,
        LocalDate fechaAltaEmpresa,
        TipoEmpleado tipoEmpleado,
        Long cuentaId,
        String username,
        Rol authority,
        Boolean cuentaActiva,
        String ultimaHabCategoria,
        LocalDate ultimaHabCaducidad,
        String situacion,
        LocalDate situacionDesde,
        LocalDate situacionHasta
) {}
