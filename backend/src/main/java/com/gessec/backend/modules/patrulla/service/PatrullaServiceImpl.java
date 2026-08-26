package com.gessec.backend.modules.patrulla.service;

import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.dto.PatrullaCreateDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaUpdateDto;
import com.gessec.backend.modules.patrulla.mapper.PatrullaMapper;
import com.gessec.backend.modules.patrulla.repository.PatrullaRepository;
import com.gessec.backend.modules.turno.service.TurnoService;
import com.gessec.backend.modules.urbanizacion.service.UrbanizacionService;
import com.gessec.backend.modules.vehiculos.service.VehiculoService;
import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import com.gessec.backend.shared.exception.DomainException;

import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.time.LocalDateTime;

@Service
public class PatrullaServiceImpl
        extends AbstractService<PatrullaEntity, PatrullaDto, PatrullaCreateDto, PatrullaUpdateDto, Long>
        implements PatrullaService {

    private final PatrullaRepository patrullaRepository;
    private final PatrullaMapper patrullaMapper;
    private final VehiculoService vehiculoService;
    private final TurnoService turnoService;
    private final UrbanizacionService urbanizacionService;
    private final EmpleadoService empleadoService;
    private final ListadoCacheService cache;

    public PatrullaServiceImpl(PatrullaRepository patrullaRepository,
                               PatrullaMapper patrullaMapper,
                               VehiculoService vehiculoService,
                               TurnoService turnoService,
                               UrbanizacionService urbanizacionService,
                               EmpleadoService empleadoService,
                               ListadoCacheService cache) {
        super(patrullaRepository, patrullaMapper);
        this.patrullaRepository = patrullaRepository;
        this.patrullaMapper = patrullaMapper;
        this.vehiculoService = vehiculoService;
        this.turnoService = turnoService;
        this.urbanizacionService = urbanizacionService;
        this.empleadoService = empleadoService;
        this.cache = cache;
    }

    @Override
    public void resolveRelations(PatrullaCreateDto createDto, PatrullaEntity entity) {
        entity.setVehiculo(vehiculoService.getEntityById(createDto.getVehiculoId()));
        entity.setTurno(turnoService.getEntityById(createDto.getTurnoId()));
        entity.setUrbanizacion(urbanizacionService.getEntityById(createDto.getUrbanizacionId()));
        entity.setVigilanteJefe(empleadoService.getEntityById(createDto.getVigilanteJefeId()));
        entity.setVigilantes(resolverVigilantes(createDto.getVigilanteIds()));

        comprobarEmpleadosDisponibles(entity, null);
    }

    @Override
    public void resolveRelations(List<PatrullaCreateDto> createDtos, List<PatrullaEntity> entities) {
        for (int i = 0; i < entities.size(); i++) {
            PatrullaCreateDto dto = createDtos.get(i);
            PatrullaEntity entity = entities.get(i);

            entity.setVehiculo(vehiculoService.getEntityById(dto.getVehiculoId()));
            entity.setTurno(turnoService.getEntityById(dto.getTurnoId()));
            entity.setUrbanizacion(urbanizacionService.getEntityById(dto.getUrbanizacionId()));
            entity.setVigilanteJefe(empleadoService.getEntityById(dto.getVigilanteJefeId()));
            entity.setVigilantes(resolverVigilantes(dto.getVigilanteIds()));

            comprobarEmpleadosDisponibles(entity, null);
        }
    }

    @Override
    public void resolveUpdateRelations(PatrullaUpdateDto updateDto, PatrullaEntity entity) {
        if (updateDto.getVehiculoId() != null) {
            entity.setVehiculo(vehiculoService.getEntityById(updateDto.getVehiculoId()));
        }
        if (updateDto.getTurnoId() != null) {
            entity.setTurno(turnoService.getEntityById(updateDto.getTurnoId()));
        }
        if (updateDto.getUrbanizacionId() != null) {
            entity.setUrbanizacion(urbanizacionService.getEntityById(updateDto.getUrbanizacionId()));
        }
        if (updateDto.getVigilanteJefeId() != null) {
            entity.setVigilanteJefe(empleadoService.getEntityById(updateDto.getVigilanteJefeId()));
        }
        if (updateDto.getVigilanteIds() != null) {
            entity.setVigilantes(resolverVigilantes(updateDto.getVigilanteIds()));
        }

        comprobarEmpleadosDisponibles(entity, entity.getId());
    }

    /** Impide solapes de vehículos y exige 24 horas entre inicios de turnos de un empleado. */
    private void comprobarEmpleadosDisponibles(PatrullaEntity nueva, Long idExcluir) {
        TurnoEntity turno = nueva.getTurno();
        if (turno == null || turno.getFechaInicio() == null) {
            return;
        }

        Map<Long, EmpleadoEntity> empleadosNuevos = empleadosPorId(nueva);

        for (PatrullaEntity existente : patrullaRepository.findByEnAltaTrueAndTurnoFechaInicioBetween(
                turno.getFechaInicio().minusDays(1), turno.getFechaInicio().plusDays(1))) {
            if (idExcluir != null && idExcluir.equals(existente.getId())) {
                continue;
            }
            if (nueva.getVehiculo() != null && existente.getVehiculo() != null
                    && nueva.getVehiculo().getId().equals(existente.getVehiculo().getId())
                    && turnosSolapados(turno, existente.getTurno())) {
                throw new DomainException(HttpStatus.CONFLICT,
                        "El vehículo " + nueva.getVehiculo().getMatricula()
                                + " ya está asignado a otra patrulla durante ese turno.");
            }

            if (iniciosSeparadosPorMenosDe24Horas(turno, existente.getTurno())) {
                for (Long idExistente : empleadosPorId(existente).keySet()) {
                    if (empleadosNuevos.containsKey(idExistente)) {
                        EmpleadoEntity e = empleadosNuevos.get(idExistente);
                        throw new DomainException(HttpStatus.CONFLICT,
                                "El vigilante " + e.getNombre() + " " + e.getApellidos()
                                        + " necesita 24 horas de descanso entre el inicio de dos turnos.");
                    }
                }
            }
        }
    }

    static boolean iniciosSeparadosPorMenosDe24Horas(TurnoEntity primero, TurnoEntity segundo) {
        if (primero == null || segundo == null || primero.getFechaInicio() == null
                || segundo.getFechaInicio() == null || primero.getHoraInicio() == null
                || segundo.getHoraInicio() == null) return false;
        LocalDateTime inicioPrimero = primero.getFechaInicio().atTime(primero.getHoraInicio());
        LocalDateTime inicioSegundo = segundo.getFechaInicio().atTime(segundo.getHoraInicio());
        return java.time.Duration.between(inicioPrimero, inicioSegundo).abs()
                .compareTo(java.time.Duration.ofHours(24)) < 0;
    }

    private static boolean turnosSolapados(TurnoEntity primero, TurnoEntity segundo) {
        if (primero == null || segundo == null || primero.getFechaInicio() == null || segundo.getFechaInicio() == null
                || primero.getHoraInicio() == null || primero.getHoraFin() == null
                || segundo.getHoraInicio() == null || segundo.getHoraFin() == null) return false;
        LocalDateTime inicioPrimero = primero.getFechaInicio().atTime(primero.getHoraInicio());
        LocalDateTime finPrimero = primero.getFechaInicio()
                .plusDays(!primero.getHoraFin().isAfter(primero.getHoraInicio()) ? 1 : 0).atTime(primero.getHoraFin());
        LocalDateTime inicioSegundo = segundo.getFechaInicio().atTime(segundo.getHoraInicio());
        LocalDateTime finSegundo = segundo.getFechaInicio()
                .plusDays(!segundo.getHoraFin().isAfter(segundo.getHoraInicio()) ? 1 : 0).atTime(segundo.getHoraFin());
        return inicioPrimero.isBefore(finSegundo) && inicioSegundo.isBefore(finPrimero);
    }

    private Map<Long, EmpleadoEntity> empleadosPorId(PatrullaEntity patrulla) {
        Map<Long, EmpleadoEntity> mapa = new HashMap<>();

        if (patrulla.getVigilanteJefe() != null) {
            mapa.put(patrulla.getVigilanteJefe().getId(), patrulla.getVigilanteJefe());
        }

        if (patrulla.getVigilantes() != null) {
            for (EmpleadoEntity e : patrulla.getVigilantes()) {
                if (e != null) {
                    mapa.put(e.getId(), e);
                }
            }
        }

        return mapa;
    }

    private List<com.gessec.backend.modules.empleado.domain.EmpleadoEntity> resolverVigilantes(List<Long> ids) {
        List<com.gessec.backend.modules.empleado.domain.EmpleadoEntity> vigilantes = new java.util.ArrayList<>();
        if (ids != null) {
            for (Long id : ids) {
                vigilantes.add(empleadoService.getEntityById(id));
            }
        }
        return vigilantes;
    }

    @Override
    public String entityName() {
        return "Patrulla";
    }

    @Override protected void afterMutation() { cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.PATRULLAS); }

    @Override
    public List<PatrullaDto> getByTurno(Long turnoId) {
        return patrullaMapper.toDtoList(patrullaRepository.findByTurnoId(turnoId));
    }
}
