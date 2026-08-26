package com.gessec.backend.modules.zona.mapper;

import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaCreateDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaUpdateDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaCreateDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.modules.zona.dto.zona.ZonaUpdateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunCreateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunUpdateDto;
import com.gessec.backend.shared.exception.IncompatibleSubtypeException;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import org.hibernate.Hibernate;
import org.mapstruct.*;

@Mapper(
        componentModel = "spring",
        uses = UrbanizacionMapper.class,
        subclassExhaustiveStrategy = SubclassExhaustiveStrategy.RUNTIME_EXCEPTION
)
public interface ZonaMapper
        extends MapperInterface<ZonaEntity, ZonaDto, ZonaCreateDto, ZonaUpdateDto> {

    // ---- CREATE: dispatcher polimórfico ----
    @Override
    @SubclassMapping(source = ResidenciaCreateDto.class, target = ResidenciaEntity.class)
    @SubclassMapping(source = ZonaComunCreateDto.class,  target = ZonaComunEntity.class)
    ZonaEntity toEntityFromCreateDto(ZonaCreateDto dto);

    // los ignores van AQUÍ, en los métodos de subtipo, no en el dispatcher
    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "tipoZona", ignore = true)
    ResidenciaEntity toEntityFromCreateDto(ResidenciaCreateDto dto);

    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    @Mapping(target = "tipoZona", ignore = true)
    ZonaComunEntity toEntityFromCreateDto(ZonaComunCreateDto dto);

    @Override
    default ZonaDto toDto(ZonaEntity entity) {
        if (entity == null) return null;
        ZonaEntity real = (ZonaEntity) Hibernate.unproxy(entity);
        if (real instanceof ResidenciaEntity r) return toDto(r);
        if (real instanceof ZonaComunEntity z)  return toDto(z);
        throw new IllegalArgumentException("Subtipo de zona no soportado: " + real.getClass());
    }

    ResidenciaDto toDto(ResidenciaEntity entity);
    ZonaComunDto  toDto(ZonaComunEntity entity);

    // ---- UPDATE: despacho manual + chequeo de tipos ----
    @Override
    default void updateEntityFromDto(ZonaUpdateDto dto, @MappingTarget ZonaEntity entity) {
        if (entity instanceof ResidenciaEntity r && dto instanceof ResidenciaUpdateDto rd) {
            updateEntityFromDto(rd, r);
        } else if (entity instanceof ZonaComunEntity z && dto instanceof ZonaComunUpdateDto zd) {
            updateEntityFromDto(zd, z);
        } else {
            throw new IncompatibleSubtypeException(
                    "El tipo de la zona no coincide con el DTO de actualización");
        }
    }

    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    void updateEntityFromDto(ResidenciaUpdateDto dto, @MappingTarget ResidenciaEntity entity);

    @Mapping(target = "id", ignore = true)
    @Mapping(target = "urbanizacion", ignore = true)
    void updateEntityFromDto(ZonaComunUpdateDto dto, @MappingTarget ZonaComunEntity entity);
}
