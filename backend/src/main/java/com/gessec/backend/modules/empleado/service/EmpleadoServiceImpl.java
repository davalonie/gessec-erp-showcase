package com.gessec.backend.modules.empleado.service;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.dto.EmpleadoCreateDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoUpdateDto;
import com.gessec.backend.modules.empleado.mapper.EmpleadoMapper;
import com.gessec.backend.modules.empleado.repository.EmpleadoRepository;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Service;

import java.time.LocalDate;
import java.time.Clock;
import java.time.LocalDateTime;
import java.time.ZoneId;
import java.util.List;
import org.springframework.http.HttpStatus;
import org.springframework.transaction.annotation.Transactional;
import com.gessec.backend.shared.exception.DomainException;

@Service
public class EmpleadoServiceImpl
        extends AbstractService<EmpleadoEntity, EmpleadoDto, EmpleadoCreateDto, EmpleadoUpdateDto, Long>
        implements EmpleadoService{

    private static final ZoneId ZONA_NEGOCIO = ZoneId.of("Europe/Madrid");
    private final ListadoCacheService cache;
    private final Clock clock;
    private final EmpleadoRepository empleadoRepository;

    public EmpleadoServiceImpl(EmpleadoRepository repository, EmpleadoMapper mapper, ListadoCacheService cache,
                               Clock clock) {
        super(repository, mapper);
        this.cache = cache;
        this.clock = clock;
        this.empleadoRepository = repository;
    }

    @Override
    public void resolveRelations(EmpleadoCreateDto empleadoCreateDto, EmpleadoEntity empleadoEntity) {
        // fechaAltaEmpresa no viene en el CreateDto y es NOT NULL: se fija al alta.
        empleadoEntity.setFechaAltaEmpresa(LocalDate.now(clock));
    }

    @Override
    public void resolveRelations(List<EmpleadoCreateDto> empleadoCreateDtos, List<EmpleadoEntity> empleadoEntities) {
        empleadoEntities.forEach(empleado -> empleado.setFechaAltaEmpresa(LocalDate.now(clock)));
    }

    @Override
    public void resolveUpdateRelations(EmpleadoUpdateDto empleadoUpdateDto, EmpleadoEntity empleadoEntity) {

    }

    @Override
    public String entityName() {
        return "Empleado";
    }

    @Override
    @Transactional
    public void darDeBaja(Long id, String motivo) {
        LocalDateTime ahora = LocalDateTime.now(clock.withZone(ZONA_NEGOCIO));
        if (empleadoRepository.tienePatrullasFuturas(id, ahora)) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "No se puede dar de baja el empleado porque está asignado a una patrulla en curso o futura. "
                            + "Reasigna o da de baja esa patrulla primero.");
        }
        super.darDeBaja(id, motivo);
    }

    @Override protected void afterMutation() {
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.EMPLEADOS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.LLAMADAS);
    }
}
