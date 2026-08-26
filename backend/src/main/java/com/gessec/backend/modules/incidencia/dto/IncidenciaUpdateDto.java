package com.gessec.backend.modules.incidencia.dto;

import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import jakarta.validation.constraints.Size;
import lombok.Data;

import java.time.LocalDateTime;

@Data
public class IncidenciaUpdateDto {

    private Long eventoId;

    private Long zonaId;

    private Long patrullaId;

    private TipoIncidencia tipo;

    private TipoPrioridad prioridad;

    @Size(max = 250, message = "La descripción no puede superar los 250 caracteres")
    private String descripcion;

    @Size(max = 250, message = "La descripción de la zona no puede superar los 250 caracteres")
    private String descripcionZona;

    private Boolean autoAsignada;

    private LocalDateTime momentoAceptacionAlerta;

}
