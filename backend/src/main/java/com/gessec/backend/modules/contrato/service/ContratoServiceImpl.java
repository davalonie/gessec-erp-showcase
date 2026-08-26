package com.gessec.backend.modules.contrato.service;


import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import com.gessec.backend.modules.contrato.dto.ContratoCreateDto;
import com.gessec.backend.modules.contrato.dto.ContratoDto;
import com.gessec.backend.modules.contrato.dto.ContratoUpdateDto;
import com.gessec.backend.modules.contrato.mapper.ContratoMapper;
import com.gessec.backend.modules.contrato.repository.ContratoRepository;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import com.gessec.backend.shared.exception.DomainException;

import java.time.LocalDate;
import java.util.List;
import java.util.Optional;

@Service
public class ContratoServiceImpl
        extends AbstractService<ContratoEntity, ContratoDto, ContratoCreateDto, ContratoUpdateDto, Long>
        implements ContratoService {

    private final ContratoRepository contratoRepository;
    private final ContratoMapper contratoMapper;
    private final UrbanizacionService urbanizacionService;
    private final ListadoCacheService cache;

    public ContratoServiceImpl(ContratoRepository repository, ContratoMapper mapper,
                               UrbanizacionService urbanizacionService, ListadoCacheService cache) {
        super(repository, mapper);
        this.contratoRepository = repository;
        this.contratoMapper = mapper;
        this.urbanizacionService = urbanizacionService;
        this.cache = cache;
    }

    @Override
    public void resolveRelations(ContratoCreateDto contratoCreateDto, ContratoEntity contratoEntity) {
        UrbanizacionEntity urbanizacionEntity = urbanizacionService.getEntityById(contratoCreateDto.getUrbanizacionId());

        comprobarNoSolapamiento(
                contratoCreateDto.getUrbanizacionId(),
                contratoCreateDto.getFechaContratacion(),
                contratoCreateDto.getFechaFin());

        validarFechas(contratoCreateDto.getFechaContratacion(), contratoCreateDto.getFechaFin());

        contratoEntity.setUrbanizacion(urbanizacionEntity);
    }

    /**
     * Impide que existan dos contratos de la misma urbanización cuyos periodos se solapen.
     * Dos periodos [ini1, fin1] y [ini2, fin2] se solapan si ini1 <= fin2 && ini2 <= fin1.
     */
    private void comprobarNoSolapamiento(Long urbanizacionId, LocalDate inicio, LocalDate fin) {
        if (inicio == null || fin == null) {
            return;
        }

        for (ContratoEntity existente : contratoRepository.findAllByUrbanizacionId(urbanizacionId)) {
            LocalDate iniExistente = existente.getFechaContratacion();
            LocalDate finExistente = existente.getFechaFin();

            if (iniExistente == null || finExistente == null) {
                continue;
            }

            boolean solapan = !inicio.isAfter(finExistente) && !iniExistente.isAfter(fin);
            if (solapan) {
                throw new DomainException(HttpStatus.CONFLICT,
                        "El periodo del contrato se solapa con un contrato existente ("
                                + iniExistente + " a " + finExistente + ") de esta urbanización.");
            }
        }
    }

    @Override
    public void resolveRelations(List<ContratoCreateDto> contratoCreateDtos, List<ContratoEntity> contratoEntities) {
        for(int i = 0; i < contratoCreateDtos.size(); i++) {
            UrbanizacionEntity urbanizacionEntity = urbanizacionService.getEntityById(contratoCreateDtos.get(i).getUrbanizacionId());

            contratoEntities.get(i).setUrbanizacion(urbanizacionEntity);
        }
    }

    @Override
    public void resolveUpdateRelations(ContratoUpdateDto contratoUpdateDto, ContratoEntity contratoEntity) {
        if(contratoUpdateDto.getUrbanizacionId() != null) {
            UrbanizacionEntity urbanizacionEntity = urbanizacionService.getEntityById(contratoUpdateDto.getUrbanizacionId());

            contratoEntity.setUrbanizacion(urbanizacionEntity);
        }

        validarFechas(contratoEntity.getFechaContratacion(), contratoEntity.getFechaFin());
    }

    private static void validarFechas(LocalDate inicio, LocalDate fin) {
        if (inicio == null || fin == null) return;
        if (inicio.getYear() < 2000 || fin.getYear() > 2100) {
            throw new DomainException(HttpStatus.BAD_REQUEST, "Las fechas del contrato deben estar entre los años 2000 y 2100.");
        }
        if (fin.isBefore(inicio.plusMonths(3))) {
            throw new DomainException(HttpStatus.BAD_REQUEST, "El contrato debe durar al menos 3 meses.");
        }
    }

    @Override
    public String entityName() {
        return "Contrato";
    }

    @Override protected void afterMutation() { cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.URBANIZACIONES); }

    @Override
    @Transactional(readOnly = true)
    public List<ContratoDto> getContratosAsociatedWithUrbanizacion(Long id) {
        return contratoMapper.toDtoList(contratoRepository.findAllByUrbanizacionId(id));
    }
}
