package com.gessec.backend.modules.incidencia.mapper;

import com.gessec.backend.modules.evento.mapper.EventoMapper;
import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.dto.IncidenciaCreateDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaUpdateDto;
import com.gessec.backend.modules.patrulla.mapper.PatrullaMapper;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.shared.dto.UrbanizacionReferenciaDto;
import com.gessec.backend.shared.dto.ZonaReferenciaDto;
import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.hibernate.Hibernate;
import org.mapstruct.*;

import java.util.List;

@Mapper(componentModel = "spring", uses = {EventoMapper.class, ZonaMapper.class, PatrullaMapper.class})
public interface IncidenciaMapper
        extends MapperInterface<IncidenciaEntity, IncidenciaDto, IncidenciaCreateDto, IncidenciaUpdateDto> {

    @Override
    @Mapping(target = "origen", ignore = true)
    @Mapping(target = "notificante", ignore = true)
    @Mapping(target = "tiempoRespuestaObjetivoMinutos", ignore = true)
    @Mapping(target = "resueltaPor", source = "resueltaPorCuenta.username")
    IncidenciaDto toDto(IncidenciaEntity entity);

    default ZonaReferenciaDto toReferencia(ZonaEntity zona) {
        if (zona == null) return null;
        ZonaEntity real = (ZonaEntity) Hibernate.unproxy(zona);
        String direccion = real instanceof ResidenciaEntity r ? r.getDireccion() : null;
        String descripcion = real instanceof ZonaComunEntity c ? c.getDescripcion() : null;
        var urbanizacion = real.getUrbanizacion();
        return new ZonaReferenciaDto(real.getId(),
                new UrbanizacionReferenciaDto(urbanizacion.getId(), urbanizacion.getNombre()),
                direccion, descripcion);
    }

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "evento", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "patrulla", ignore = true)
    @Mapping(target = "momentoAceptacionAlerta", ignore = true)
    @Mapping(target = "momentoLlegadaLugar", ignore = true)
    @Mapping(target = "informeResolucion", ignore = true)
    @Mapping(target = "estado", ignore = true)
    @Mapping(target = "momentoResolucion", ignore = true)
    @Mapping(target = "resueltaPorCuenta", ignore = true)
    @Mapping(target = "origenResolucion", ignore = true)
    IncidenciaEntity toEntityFromCreateDto(IncidenciaCreateDto createDto);

    @Override
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "evento", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "patrulla", ignore = true)
    @Mapping(target = "momentoAceptacionAlerta", ignore = true)
    @Mapping(target = "momentoLlegadaLugar", ignore = true)
    @Mapping(target = "informeResolucion", ignore = true)
    @Mapping(target = "estado", ignore = true)
    @Mapping(target = "momentoResolucion", ignore = true)
    @Mapping(target = "resueltaPorCuenta", ignore = true)
    @Mapping(target = "origenResolucion", ignore = true)
    List<IncidenciaEntity> toEntityListFromCreateDtos(List<IncidenciaCreateDto> createDtos);

    @Override
    @BeanMapping(nullValuePropertyMappingStrategy = NullValuePropertyMappingStrategy.IGNORE)
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "version", ignore = true)
    @Mapping(target = "evento", ignore = true)
    @Mapping(target = "zona", ignore = true)
    @Mapping(target = "patrulla", ignore = true)
    @Mapping(target = "estado", ignore = true)
    @Mapping(target = "momentoLlegadaLugar", ignore = true)
    @Mapping(target = "momentoResolucion", ignore = true)
    @Mapping(target = "informeResolucion", ignore = true)
    @Mapping(target = "resueltaPorCuenta", ignore = true)
    @Mapping(target = "origenResolucion", ignore = true)
    void updateEntityFromDto(IncidenciaUpdateDto updateDto, @MappingTarget IncidenciaEntity entity);

    @AfterMapping
    default void completarOrigen(IncidenciaEntity entity, @MappingTarget IncidenciaDto dto) {
        Object evento = entity.getEvento() == null ? null : Hibernate.unproxy(entity.getEvento());

        if (evento instanceof LlamadaEntity llamada) {
            dto.setOrigen("Llamada telefónica");
            if (llamada.getResidente() != null) {
                dto.setNotificante((llamada.getResidente().getNombre() + " "
                        + llamada.getResidente().getApellidos()).trim());
            } else {
                dto.setNotificante("Teléfono " + llamada.getTelefono());
            }
        } else if (evento instanceof AlarmaActivaEntity activacion) {
            dto.setOrigen("Alarma");
            dto.setNotificante("Alarma #" + activacion.getAlarma().getId()
                    + " · " + activacion.getAlarma().getTipo().name().replace('_', ' '));
        } else {
            dto.setOrigen("Evento");
            dto.setNotificante("Sistema");
        }
    }

}
