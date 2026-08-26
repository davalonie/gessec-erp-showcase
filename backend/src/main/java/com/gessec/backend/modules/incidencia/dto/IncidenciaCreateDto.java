package com.gessec.backend.modules.incidencia.dto;

import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Size;
import lombok.Data;

@Data
public class IncidenciaCreateDto {

    @NotNull(message = "El evento de origen es obligatorio")
    private Long eventoId;

    @NotNull(message = "La zona es obligatoria")
    private Long zonaId;

    private Long patrullaId;

    @NotNull(message = "El tipo de incidencia es obligatorio")
    private TipoIncidencia tipo;

    private TipoPrioridad prioridad;

    @Size(max = 250, message = "La descripción no puede superar los 250 caracteres")
    private String descripcion;

    @Size(max = 250, message = "La descripción de la zona no puede superar los 250 caracteres")
    private String descripcionZona;

    private Boolean autoAsignada;

}
