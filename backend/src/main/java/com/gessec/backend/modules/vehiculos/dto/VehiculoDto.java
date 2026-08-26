package com.gessec.backend.modules.vehiculos.dto;

import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDate;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class VehiculoDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private String matricula;

    private LocalDate fechaMatriculacion;

    private String marca;

    private String modelo;

    private String detalles;

}
