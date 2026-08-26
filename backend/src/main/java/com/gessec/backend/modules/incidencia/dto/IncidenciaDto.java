package com.gessec.backend.modules.incidencia.dto;

import com.gessec.backend.modules.evento.dto.EventoDto;
import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.modules.incidencia.domain.EstadoIncidencia;
import com.gessec.backend.modules.incidencia.domain.OrigenResolucion;
import com.gessec.backend.shared.dto.PatrullaReferenciaDto;
import com.gessec.backend.shared.dto.ZonaReferenciaDto;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import lombok.Data;

import java.time.LocalDateTime;

@Data
public class IncidenciaDto
        implements DataTransferObjectInterface<Long> {

    private Long id;

    private EventoDto evento;

    private ZonaReferenciaDto zona;

    private PatrullaReferenciaDto patrulla;

    private TipoIncidencia tipo;

    private TipoPrioridad prioridad;

    private String descripcion;

    private String descripcionZona;

    private Boolean autoAsignada;

    private LocalDateTime momentoAceptacionAlerta;

    private LocalDateTime momentoLlegadaLugar;

    private EstadoIncidencia estado;

    private LocalDateTime momentoResolucion;

    private String resueltaPor;

    private OrigenResolucion origenResolucion;

    private String informeResolucion;

    private String origen;

    private String notificante;
    private Integer tiempoRespuestaObjetivoMinutos;

}
