package com.gessec.backend.modules.patrulla.dto;

import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.util.List;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class PatrullaDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private VehiculoDto vehiculo;

    private TurnoDto turno;

    private UrbanizacionDto urbanizacion;

    private EmpleadoDto vigilanteJefe;

    private List<EmpleadoDto> vigilantes;

    private Double latitud;

    private Double longitud;

    /** Estado operativo derivado (Futuro / En servicio libre / En servicio ocupado / Caducado).
     *  Solo lo rellena {@code PatrullaListadoController}. */
    private String estado;

}
