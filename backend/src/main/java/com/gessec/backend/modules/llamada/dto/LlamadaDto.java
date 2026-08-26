package com.gessec.backend.modules.llamada.dto;

import com.gessec.backend.shared.dto.EmpleadoReferenciaDto;
import com.gessec.backend.modules.evento.dto.EventoDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class LlamadaDto
        extends EventoDto {

    // id y momento se heredan de EventoDto.

    private EmpleadoReferenciaDto operador;

    private String telefono;

    private String descripcion;

    private Integer duracion;

    private Long incidenciaAsociadaId;

}
