package com.gessec.backend.modules.residente.dto;

import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

@Data
public class ResidenteDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private String nif;

    private String nombre;

    private String apellidos;

    private String telefono;

    private ResidenciaDto residencia;

}
