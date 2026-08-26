package com.gessec.backend.modules.vehiculos.service;

import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.dto.VehiculoCreateDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoUpdateDto;
import com.gessec.backend.modules.vehiculos.mapper.VehiculoMapper;
import com.gessec.backend.modules.vehiculos.repository.VehiculoRepository;
import com.gessec.backend.modules.zona.mapper.ZonaMapper;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import org.springframework.stereotype.Service;
import org.springframework.http.HttpStatus;
import com.gessec.backend.shared.exception.DomainException;
import org.springframework.transaction.annotation.Transactional;

import java.time.Clock;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.ZoneId;
import java.util.List;

@Service
public class VehiculoServiceImpl
        extends AbstractService<VehiculoEntity, VehiculoDto, VehiculoCreateDto, VehiculoUpdateDto, Long>
        implements VehiculoService {

    private static final ZoneId ZONA_NEGOCIO = ZoneId.of("Europe/Madrid");
    private final Clock clock;
    private final VehiculoRepository vehiculoRepository;

    public VehiculoServiceImpl(VehiculoRepository vehiculoRepository, VehiculoMapper vehiculoMapper, ZonaMapper zonaMapper, Clock clock) {
        super(vehiculoRepository, vehiculoMapper);
        this.clock = clock;
        this.vehiculoRepository = vehiculoRepository;
    }


    @Override
    public void resolveRelations(VehiculoCreateDto createDto, VehiculoEntity entity){
        validarFechaMatriculacion(createDto.getFechaMatriculacion());
    }

    @Override
    public void resolveRelations(List<VehiculoCreateDto> createDtos, List<VehiculoEntity> entities){
        createDtos.forEach(dto -> validarFechaMatriculacion(dto.getFechaMatriculacion()));
    }

    @Override
    public void resolveUpdateRelations(VehiculoUpdateDto updateDto, VehiculoEntity entity){
        validarFechaMatriculacion(entity.getFechaMatriculacion());
    }

    @Override
    public String entityName() { return "Vehiculo"; }

    @Override
    @Transactional
    public void darDeBaja(Long id, String motivo) {
        LocalDateTime ahora = LocalDateTime.now(clock.withZone(ZONA_NEGOCIO));
        if (vehiculoRepository.tienePatrullasFuturas(id, ahora)) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "No se puede dar de baja el vehículo porque está asignado a una patrulla en curso o futura. "
                            + "Reasigna o da de baja esa patrulla primero.");
        }
        super.darDeBaja(id, motivo);
    }

    private void validarFechaMatriculacion(LocalDate fecha) {
        if (fecha != null && fecha.isAfter(LocalDate.now(clock.withZone(ZONA_NEGOCIO)))) {
            throw new DomainException(HttpStatus.BAD_REQUEST,
                    "La fecha de matriculación no puede ser posterior a hoy.");
        }
    }


}
