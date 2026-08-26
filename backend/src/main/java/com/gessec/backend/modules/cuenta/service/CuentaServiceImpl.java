package com.gessec.backend.modules.cuenta.service;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.dto.CuentaCreateDto;
import com.gessec.backend.modules.cuenta.dto.CuentaDto;
import com.gessec.backend.modules.cuenta.dto.CuentaUpdateDto;
import com.gessec.backend.modules.cuenta.mapper.CuentaMapper;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;

import java.time.Instant;
import java.time.Clock;
import java.util.List;


@Service
public class CuentaServiceImpl
        extends AbstractService<CuentaEntity, CuentaDto, CuentaCreateDto, CuentaUpdateDto, Long>
        implements CuentaService {

    private final EmpleadoService empleadoService;
    private final PasswordEncoder passwordEncoder;
    private final ListadoCacheService cache;
    private final Clock clock;

    public CuentaServiceImpl(CuentaRepository repository, CuentaMapper mapper, EmpleadoService empleadoService,
                             PasswordEncoder passwordEncoder, ListadoCacheService cache, Clock clock) {
        super(repository, mapper);
        this.empleadoService = empleadoService;
        this.passwordEncoder = passwordEncoder;
        this.cache = cache;
        this.clock = clock;
    }

    @Override
    public void resolveRelations(CuentaCreateDto cuentaCreateDto, CuentaEntity cuentaEntity) {
        cuentaEntity.setPassword(passwordEncoder.encode(cuentaCreateDto.getPassword()));

        if(cuentaCreateDto.getEmpleadoId() != null){
            EmpleadoEntity empleado = empleadoService.getEntityById(cuentaCreateDto.getEmpleadoId());
            cuentaEntity.setEmpleado(empleado);
        }
    }

    @Override
    public void resolveRelations(List<CuentaCreateDto> cuentaCreateDtos, List<CuentaEntity> cuentaEntities) {

        for(int i = 0; i < cuentaCreateDtos.size(); i++){
            cuentaEntities.get(i).setPassword(passwordEncoder.encode(cuentaCreateDtos.get(i).getPassword()));

            Long idActual = cuentaCreateDtos.get(i).getEmpleadoId();
            if(idActual != null){
                EmpleadoEntity empleado = empleadoService.getEntityById(idActual);
                cuentaEntities.get(i).setEmpleado(empleado);
            }
        }

    }

    @Override
    public void resolveUpdateRelations(CuentaUpdateDto cuentaUpdateDto, CuentaEntity cuentaEntity) {
        if(cuentaUpdateDto.getPassword() != null){
            cuentaEntity.setPassword(passwordEncoder.encode(cuentaUpdateDto.getPassword()));
        }

        if (cuentaUpdateDto.getPassword() != null
                || cuentaUpdateDto.getActiva() != null
                || cuentaUpdateDto.getAuthority() != null) {
            cuentaEntity.setTokensValidosDesde(clock.instant());
        }

        if(cuentaUpdateDto.getEmpleadoId() != null){
            EmpleadoEntity empleado = empleadoService.getEntityById(cuentaUpdateDto.getEmpleadoId());
            cuentaEntity.setEmpleado(empleado);

        }
    }

    @Override
    public String entityName() {
        return "Cuenta";
    }

    @Override protected void afterMutation() { cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.EMPLEADOS); }
}
