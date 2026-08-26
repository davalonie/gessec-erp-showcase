package com.gessec.backend.modules.evento.mapper;

import com.gessec.backend.modules.alarma.mapper.AlarmaMapper;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.evento.domain.EventoEntity;
import com.gessec.backend.modules.evento.dto.EventoDto;
import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import org.hibernate.Hibernate;
import org.mapstruct.Mapper;
import org.mapstruct.Mapping;

/**
 * Mapper polimórfico de eventos: solo lectura (EventoEntity → EventoDto),
 * despachando al subtipo real. Los eventos se crean por su propio subtipo
 * (/llamadas, /alarmas_activas), no de forma genérica.
 */
@Mapper(componentModel = "spring", uses = {EmpleadoMapper.class, AlarmaMapper.class})
public interface EventoMapper {

    default EventoDto toDto(EventoEntity entity) {
        if (entity == null) {
            return null;
        }

        EventoEntity real = (EventoEntity) Hibernate.unproxy(entity);

        if (real instanceof LlamadaEntity llamada) {
            return toLlamadaDto(llamada);
        }
        if (real instanceof AlarmaActivaEntity alarmaActiva) {
            return toAlarmaActivaDto(alarmaActiva);
        }

        throw new IllegalArgumentException("Subtipo de evento no soportado: " + real.getClass());
    }

    @Mapping(target = "incidenciaAsociadaId", ignore = true)
    LlamadaDto toLlamadaDto(LlamadaEntity entity);

    @Mapping(target = "incidenciaAsociadaId", ignore = true)
    AlarmaActivaDto toAlarmaActivaDto(AlarmaActivaEntity entity);

}
