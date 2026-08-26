package com.gessec.backend.modules.alarmaactiva.service;


import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.service.AlarmaService;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaCreateDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaUpdateDto;
import com.gessec.backend.modules.alarmaactiva.mapper.AlarmaActivaMapper;
import com.gessec.backend.modules.alarmaactiva.repository.AlarmaActivaRepository;
import com.gessec.backend.shared.cache.ListadoCacheService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.time.Clock;
import java.time.LocalDateTime;
import java.util.Map;
import java.util.stream.Collectors;

@Service
public class AlarmaActivaServiceImpl
        extends AbstractService<AlarmaActivaEntity, AlarmaActivaDto, AlarmaActivaCreateDto, AlarmaActivaUpdateDto, Long>
        implements AlarmaActivaService {

    private final AlarmaActivaRepository alarmaActivaRepository;
    private final AlarmaActivaMapper alarmaActivaMapper;
    private final AlarmaService alarmaService;
    private final ListadoCacheService listadoCacheService;
    private final Clock clock;

    public AlarmaActivaServiceImpl(AlarmaActivaRepository alarmaActivaRepository, AlarmaActivaMapper alarmaActivaMapper,
                                  AlarmaService alarmaService, ListadoCacheService listadoCacheService, Clock clock){
        super(alarmaActivaRepository, alarmaActivaMapper);
        this.alarmaActivaRepository = alarmaActivaRepository;
        this.alarmaActivaMapper = alarmaActivaMapper;
        this.alarmaService = alarmaService;
        this.listadoCacheService = listadoCacheService;
        this.clock = clock;
    }

    @Override
    public AlarmaActivaDto create(AlarmaActivaCreateDto createDto) {
        AlarmaActivaDto dto = super.create(createDto);
        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
        return dto;
    }

    @Override
    public List<AlarmaActivaDto> createList(List<AlarmaActivaCreateDto> createDtos) {
        List<AlarmaActivaDto> dtos = super.createList(createDtos);
        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
        return dtos;
    }

    @Override
    public AlarmaActivaDto updateById(Long id, AlarmaActivaUpdateDto updateDto) {
        AlarmaActivaDto dto = super.updateById(id, updateDto);
        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
        return dto;
    }

    @Override
    public void deleteById(Long id) {
        super.deleteById(id);
        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
    }

    @Override
    public void deleteByIds(List<Long> ids) {
        super.deleteByIds(ids);
        listadoCacheService.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
    }


    @Override
    public void resolveRelations(AlarmaActivaCreateDto createDto, AlarmaActivaEntity entity){
        AlarmaEntity alarmaEntity = alarmaService.getEntityById(createDto.getAlarmaId());
        if (!Boolean.TRUE.equals(alarmaEntity.getActiva())) {
            throw new IllegalArgumentException("La alarma está desactivada y no admite activaciones");
        }
        entity.setAlarma(alarmaEntity);
        if (entity.getMomento() == null) entity.setMomento(LocalDateTime.now(clock));
        if (entity.getUltimoDisparo() == null) entity.setUltimoDisparo(entity.getMomento());
    }

    @Override
    public void resolveRelations(List<AlarmaActivaCreateDto> createDtos, List<AlarmaActivaEntity> entities){
        Map<Long, AlarmaEntity> alarmas = createDtos.stream()
                .map(AlarmaActivaCreateDto::getAlarmaId)
                .distinct()
                .collect(Collectors.toMap(id -> id, alarmaService::getEntityById));

        for (int i = 0; i < entities.size(); i++) {
            Long alarmaId = createDtos.get(i).getAlarmaId();
            if (!Boolean.TRUE.equals(alarmas.get(alarmaId).getActiva())) {
                throw new IllegalArgumentException("La alarma " + alarmaId + " está desactivada y no admite activaciones");
            }
            entities.get(i).setAlarma(alarmas.get(alarmaId));
            if (entities.get(i).getMomento() == null) entities.get(i).setMomento(LocalDateTime.now(clock));
            if (entities.get(i).getUltimoDisparo() == null) {
                entities.get(i).setUltimoDisparo(entities.get(i).getMomento());
            }
        }
    }

    @Override
    public void resolveUpdateRelations(AlarmaActivaUpdateDto updateDto, AlarmaActivaEntity entity){

    }

    @Override
    public String entityName() { return "Alarma Activa"; }

    @Override
    @Transactional(readOnly = true)
    public List<AlarmaActivaDto> getByAlarma(Long alarmaId) {
        return alarmaActivaMapper.toDtoList(alarmaActivaRepository.findByAlarmaIdOrderByMomentoDesc(alarmaId));
    }

}
