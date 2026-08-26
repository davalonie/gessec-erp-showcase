package com.gessec.backend.modules.zona.service;

import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaCreateDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaUpdateDto;
import com.gessec.backend.modules.zona.mapper.ResidenciaMapper;
import com.gessec.backend.modules.zona.repository.ResidenciaRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;

@Service
public class ResidenciaServiceImpl
        extends AbstractService<ResidenciaEntity, ResidenciaDto, ResidenciaCreateDto, ResidenciaUpdateDto, Long>
        implements ResidenciaService {

    private final ResidenciaRepository residenciaRepository;
    private final ResidenciaMapper residenciaMapper;
    private final UrbanizacionService urbanizacionService;

    public ResidenciaServiceImpl(ResidenciaRepository residenciaRepository,
                                 ResidenciaMapper residenciaMapper,
                                 UrbanizacionService urbanizacionService) {
        super(residenciaRepository, residenciaMapper);
        this.residenciaRepository = residenciaRepository;
        this.residenciaMapper = residenciaMapper;
        this.urbanizacionService = urbanizacionService;
    }

    @Override
    public void resolveRelations(ResidenciaCreateDto createDto, ResidenciaEntity entity) {
        entity.setUrbanizacion(urbanizacionService.getEntityById(createDto.getUrbanizacionId()));
    }

    @Override
    public void resolveRelations(List<ResidenciaCreateDto> createDtos, List<ResidenciaEntity> entities) {
        for (int i = 0; i < entities.size(); i++) {
            entities.get(i).setUrbanizacion(
                    urbanizacionService.getEntityById(createDtos.get(i).getUrbanizacionId()));
        }
    }

    @Override
    public void resolveUpdateRelations(ResidenciaUpdateDto updateDto, ResidenciaEntity entity) {
        if (updateDto.getUrbanizacionId() != null) {
            entity.setUrbanizacion(urbanizacionService.getEntityById(updateDto.getUrbanizacionId()));
        }
    }

    @Override
    public String entityName() {
        return "Residencia";
    }

    @Override
    @Transactional(readOnly = true)
    public List<ResidenciaDto> getByUrbanizacion(Long urbanizacionId) {
        return residenciaRepository.findByUrbanizacionId(urbanizacionId).stream()
                .map(residenciaMapper::toDto)
                .toList();
    }
}
