package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunCreateDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunUpdateDto;
import com.gessec.backend.modules.zona.mapper.ZonaComunMapper;
import com.gessec.backend.modules.zona.repository.ZonaComunRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;

@Service
public class ZonaComunServiceImpl
        extends AbstractService<ZonaComunEntity, ZonaComunDto, ZonaComunCreateDto, ZonaComunUpdateDto, Long>
        implements ZonaComunService {

    private final ZonaComunRepository zonaComunRepository;
    private final ZonaComunMapper zonaComunMapper;
    private final UrbanizacionService urbanizacionService;

    public ZonaComunServiceImpl(ZonaComunRepository zonaComunRepository,
                                ZonaComunMapper zonaComunMapper,
                                UrbanizacionService urbanizacionService) {
        super(zonaComunRepository, zonaComunMapper);
        this.zonaComunRepository = zonaComunRepository;
        this.zonaComunMapper = zonaComunMapper;
        this.urbanizacionService = urbanizacionService;
    }

    @Override
    public void resolveRelations(ZonaComunCreateDto createDto, ZonaComunEntity entity) {
        entity.setUrbanizacion(urbanizacionService.getEntityById(createDto.getUrbanizacionId()));
    }

    @Override
    public void resolveRelations(List<ZonaComunCreateDto> createDtos, List<ZonaComunEntity> entities) {
        for (int i = 0; i < entities.size(); i++) {
            entities.get(i).setUrbanizacion(
                    urbanizacionService.getEntityById(createDtos.get(i).getUrbanizacionId()));
        }
    }

    @Override
    public void resolveUpdateRelations(ZonaComunUpdateDto updateDto, ZonaComunEntity entity) {
        if (updateDto.getUrbanizacionId() != null) {
            entity.setUrbanizacion(urbanizacionService.getEntityById(updateDto.getUrbanizacionId()));
        }
    }

    @Override
    public String entityName() {
        return "ZonaComún";
    }

    @Override
    @Transactional(readOnly = true)
    public List<ZonaComunDto> getByUrbanizacion(Long urbanizacionId) {
        return zonaComunRepository.findByUrbanizacionId(urbanizacionId).stream()
                .map(zonaComunMapper::toDto)
                .toList();
    }
}
