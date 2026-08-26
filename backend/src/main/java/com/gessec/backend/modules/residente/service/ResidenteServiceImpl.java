package com.gessec.backend.modules.residente.service;

import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import com.gessec.backend.modules.residente.dto.ResidenteCreateDto;
import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.residente.dto.ResidenteUpdateDto;
import com.gessec.backend.modules.residente.mapper.ResidenteMapper;
import com.gessec.backend.modules.residente.repository.ResidenteRepository;
import com.gessec.backend.modules.zona.service.ResidenciaService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;

import java.util.List;

@Service
public class ResidenteServiceImpl
        extends AbstractService<ResidenteEntity, ResidenteDto, ResidenteCreateDto, ResidenteUpdateDto, Long>
        implements ResidenteService {

    private final ResidenciaService residenciaService;

    public ResidenteServiceImpl(ResidenteRepository repository, ResidenteMapper mapper, ResidenciaService residenciaService) {
        super(repository, mapper);
        this.residenciaService = residenciaService;
    }

    @Override
    public void resolveRelations(ResidenteCreateDto residenteCreateDto, ResidenteEntity residenteEntity) {
        residenteEntity.setResidencia(
                residenciaService.getEntityById(residenteCreateDto.getResidenciaId()));
    }

    @Override
    public void resolveRelations(List<ResidenteCreateDto> residenteCreateDtos, List<ResidenteEntity> residenteEntities) {
        for (int i = 0; i < residenteEntities.size(); i++) {
            residenteEntities.get(i).setResidencia(
                    residenciaService.getEntityById(residenteCreateDtos.get(i).getResidenciaId()));
        }
    }

    @Override
    public void resolveUpdateRelations(ResidenteUpdateDto residenteUpdateDto, ResidenteEntity residenteEntity) {
        if (residenteUpdateDto.getResidenciaId() != null) {
            residenteEntity.setResidencia(
                    residenciaService.getEntityById(residenteUpdateDto.getResidenciaId()));
        }
    }

    @Override
    public String entityName() {
        return "Residente";
    }
}
