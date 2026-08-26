package com.gessec.backend.modules.llamada.service;

import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import com.gessec.backend.modules.llamada.dto.LlamadaCreateDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaUpdateDto;
import com.gessec.backend.modules.llamada.mapper.LlamadaMapper;
import com.gessec.backend.modules.llamada.repository.LlamadaRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.stereotype.Service;

import java.time.LocalDateTime;
import java.time.Clock;
import java.util.List;

@Service
public class LlamadaServiceImpl
        extends AbstractService<LlamadaEntity, LlamadaDto, LlamadaCreateDto, LlamadaUpdateDto, Long>
        implements LlamadaService {

    private final EmpleadoService empleadoService;
    private final ListadoCacheService cache;
    private final Clock clock;

    public LlamadaServiceImpl(LlamadaRepository repository, LlamadaMapper mapper, EmpleadoService empleadoService,
                              ListadoCacheService cache, Clock clock) {
        super(repository, mapper);
        this.empleadoService = empleadoService;
        this.cache = cache;
        this.clock = clock;
    }

    @Override
    public void resolveRelations(LlamadaCreateDto llamadaCreateDto, LlamadaEntity llamadaEntity) {
        llamadaEntity.setOperador(empleadoService.getEntityById(llamadaCreateDto.getOperadorId()));

        if (llamadaEntity.getMomento() == null) {
            llamadaEntity.setMomento(LocalDateTime.now(clock));
        }
    }

    @Override
    public void resolveRelations(List<LlamadaCreateDto> llamadaCreateDtos, List<LlamadaEntity> llamadaEntities) {
        for (int i = 0; i < llamadaEntities.size(); i++) {
            LlamadaEntity entity = llamadaEntities.get(i);
            entity.setOperador(empleadoService.getEntityById(llamadaCreateDtos.get(i).getOperadorId()));

            if (entity.getMomento() == null) {
                entity.setMomento(LocalDateTime.now(clock));
            }
        }
    }

    @Override
    public void resolveUpdateRelations(LlamadaUpdateDto llamadaUpdateDto, LlamadaEntity llamadaEntity) {
        if (llamadaUpdateDto.getOperadorId() != null) {
            llamadaEntity.setOperador(empleadoService.getEntityById(llamadaUpdateDto.getOperadorId()));
        }
    }

    @Override
    public String entityName() {
        return "Llamada";
    }

    @Override protected void afterMutation() { cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.LLAMADAS); }
}
