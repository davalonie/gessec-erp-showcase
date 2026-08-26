package com.gessec.backend.modules.contrato.dto;

import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

import java.time.LocalDate;

@Data
public class ContratoDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private Integer numMinPatrullasSemanales;

    private Integer tiempoRespuesta;

    private Double penalizacionEconomica;

    private LocalDate fechaContratacion;

    private LocalDate fechaFin;

    private UrbanizacionDto urbanizacion;

}