package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.zona.dto.zona.ZonaCreateDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaUpdateDto;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.modules.zona.repository.ZonaRepository;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

@Service
public class ZonaServiceImpl
        extends AbstractService<ZonaEntity, ZonaDto, ZonaCreateDto, ZonaUpdateDto, Long>
        implements ZonaService{


    private final ZonaRepository zonaRepository;

    private final ZonaMapper zonaMapper;

    private final UrbanizacionService urbanizacionService;


    public ZonaServiceImpl(ZonaRepository zonaRepository, ZonaMapper zonaMapper, UrbanizacionService urbanizacionService){
        super(zonaRepository,zonaMapper);
        this.zonaRepository = zonaRepository;
        this.zonaMapper = zonaMapper;
        this.urbanizacionService = urbanizacionService;
    }


    @Override
    public void resolveRelations(ZonaCreateDto createDto, ZonaEntity entity){
        entity.setUrbanizacion(urbanizacionService.getEntityById(createDto.getUrbanizacionId()));
    }

    @Override
    public void resolveRelations(List<ZonaCreateDto> createDtos, List<ZonaEntity> entities){
        Map<Long, UrbanizacionEntity> urbanizaciones = createDtos.stream()
                .map(ZonaCreateDto::getUrbanizacionId)
                .distinct()
                .collect(Collectors.toMap(id -> id, urbanizacionService::getEntityById));

        for (int i = 0; i < entities.size(); i++) {
            Long urbanizacionId = createDtos.get(i).getUrbanizacionId();
            entities.get(i).setUrbanizacion(urbanizaciones.get(urbanizacionId));
        }
    }

    @Override
    public void resolveUpdateRelations(ZonaUpdateDto updateDto, ZonaEntity entity){
        if(updateDto.getUrbanizacionId() != null){
            UrbanizacionEntity urbanizacionEntity = urbanizacionService.getEntityById(updateDto.getUrbanizacionId());

            entity.setUrbanizacion(urbanizacionEntity);
        }
    }

    @Override
    public String entityName() { return "Zona"; }


    @Override
    @Transactional(readOnly = true)
    public List<ZonaDto> getZonasAsociatedWithUrbanizacion(Long urbanizacionId) {
        return zonaMapper.toDtoList(zonaRepository.findAllByUrbanizacionId(urbanizacionId));
    }
}
