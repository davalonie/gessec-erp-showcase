package com.gessec.backend.modules.alarmaactiva.dto;

import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.evento.dto.EventoDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@AllArgsConstructor
@NoArgsConstructor
public class AlarmaActivaDto
        extends EventoDto {

    // id y momento se heredan de EventoDto.

    private AlarmaDto alarma;

    private EstadoActivacion estadoActivacion;

    private LocalDateTime ultimoDisparo;

    // Se rellena en los listados para que el frontend no descargue todas las incidencias.
    private Long incidenciaAsociadaId;

}
