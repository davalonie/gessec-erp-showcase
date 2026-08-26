package com.gessec.backend.modules.alarma.service;

import com.gessec.backend.modules.alarma.dto.AlarmaUpdateDto;
import com.gessec.backend.modules.alarma.mapper.AlarmaMapper;
import com.gessec.backend.modules.alarma.repository.AlarmaRepository;
import com.gessec.backend.modules.alarma.dto.AlarmaCreateDto;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.modules.zona.service.ZonaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.stereotype.Service;

import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

@Service
public class AlarmaServiceImpl
        extends AbstractService<AlarmaEntity, AlarmaDto, AlarmaCreateDto, AlarmaUpdateDto, Long>
        implements AlarmaService {

    private final ZonaService zonaService;
    private final ListadoCacheService cache;

    public AlarmaServiceImpl(AlarmaRepository repository, AlarmaMapper mapper, ZonaService zonaService,
                             ListadoCacheService cache) {
        super(repository, mapper);
        this.zonaService = zonaService;
        this.cache = cache;
    }


    @Override
    public void resolveRelations(AlarmaCreateDto createDto, AlarmaEntity entity){
        ZonaEntity zona = zonaService.getEntityById(createDto.getZonaId());
        entity.setZona(zona);
    }

    @Override
    public void resolveRelations(List<AlarmaCreateDto> createDtos, List<AlarmaEntity> entities){
        Map<Long, ZonaEntity> zonas = createDtos.stream()
                .map(AlarmaCreateDto::getZonaId)
                .distinct()
                .collect(Collectors.toMap(id -> id, zonaService::getEntityById));

        for (int i = 0; i < entities.size(); i++) {
            Long zonaId = createDtos.get(i).getZonaId();
            entities.get(i).setZona(zonas.get(zonaId));
        }
    }

    @Override
    public void resolveUpdateRelations(AlarmaUpdateDto updateDto, AlarmaEntity entity){
        if(updateDto.getZonaId() != null){
            ZonaEntity zonaEntity = zonaService.getEntityById(updateDto.getZonaId());

            entity.setZona(zonaEntity);
        }
    }

    @Override
    public String entityName() { return "Alarma"; }

    @Override protected void afterMutation() {
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.ALARMAS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
    }
}
