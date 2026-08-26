package com.gessec.backend.modules.incidencia.service;

import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.dto.IncidenciaCreateDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaUpdateDto;
import com.gessec.backend.modules.incidencia.dto.ResolverIncidenciaDto;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;

public interface IncidenciaService
        extends ServiceInterface<IncidenciaEntity, IncidenciaDto, IncidenciaCreateDto, IncidenciaUpdateDto, Long> {
    IncidenciaDto registrarLlegada(Long id);
    IncidenciaDto resolver(Long id, ResolverIncidenciaDto comando, String username);
    IncidenciaDto asignarPatrulla(Long id, Long patrullaId);
    IncidenciaDto cambiarPrioridad(Long id, TipoPrioridad prioridad);
    IncidenciaDto cancelar(Long id, String motivo, String username);
    IncidenciaDto reabrir(Long id);
}
