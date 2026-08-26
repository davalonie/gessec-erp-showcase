package com.gessec.backend.modules.urbanizacion.service;

import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionUpdateDto;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.modules.urbanizacion.mapper.UrbanizacionMapper;
import com.gessec.backend.modules.urbanizacion.repository.UrbanizacionRepository;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionCreateDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.time.Clock;
import java.time.LocalDateTime;
import java.time.ZoneId;
import org.springframework.http.HttpStatus;
import com.gessec.backend.shared.exception.DomainException;

@Service
@Transactional
public class UrbanizacionServiceImpl
        extends AbstractService<UrbanizacionEntity, UrbanizacionDto, UrbanizacionCreateDto, UrbanizacionUpdateDto, Long>
        implements UrbanizacionService{

    private static final ZoneId ZONA_NEGOCIO = ZoneId.of("Europe/Madrid");
    private final ListadoCacheService cache;
    private final UrbanizacionRepository urbanizacionRepository;
    private final Clock clock;

    public UrbanizacionServiceImpl(UrbanizacionRepository urbanizacionRepository, UrbanizacionMapper urbanizacionMapper,
                                    ZonaMapper zonaMapper, ListadoCacheService cache, Clock clock) {
        super(urbanizacionRepository, urbanizacionMapper);
        this.cache = cache;
        this.urbanizacionRepository = urbanizacionRepository;
        this.clock = clock;
    }


    @Override
    public void resolveRelations(UrbanizacionCreateDto createDto, UrbanizacionEntity entity){

    }

    @Override
    public void resolveRelations(List<UrbanizacionCreateDto> createDtos, List<UrbanizacionEntity> entities){

    }

    @Override
    public void resolveUpdateRelations(UrbanizacionUpdateDto updateDto, UrbanizacionEntity entity){

    }

    @Override
    public String entityName() { return "Urbanizacion"; }

    @Override
    public void darDeBaja(Long id, String motivo) {
        LocalDateTime ahora = LocalDateTime.now(clock.withZone(ZONA_NEGOCIO));
        if (urbanizacionRepository.tienePatrullasFuturas(id, ahora)) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "No se puede dar de baja la urbanización porque tiene una patrulla en curso o futura. "
                            + "Reasigna o da de baja esa patrulla primero.");
        }
        super.darDeBaja(id, motivo);
    }

    @Override protected void afterMutation() {
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.URBANIZACIONES);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.ALARMAS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.PATRULLAS);
    }


}
