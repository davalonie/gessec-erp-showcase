package com.gessec.backend.modules.incidencia.service;

import com.gessec.backend.modules.evento.domain.EventoEntity;
import com.gessec.backend.modules.evento.repository.EventoRepository;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.domain.EstadoIncidencia;
import com.gessec.backend.modules.incidencia.dto.IncidenciaCreateDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaDto;
import com.gessec.backend.modules.incidencia.dto.IncidenciaUpdateDto;
import com.gessec.backend.modules.incidencia.dto.ResolverIncidenciaDto;
import com.gessec.backend.modules.incidencia.domain.TipoPrioridad;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import com.gessec.backend.modules.incidencia.mapper.IncidenciaMapper;
import com.gessec.backend.modules.incidencia.repository.IncidenciaRepository;
import com.gessec.backend.modules.patrulla.service.PatrullaService;
import com.gessec.backend.modules.patrulla.repository.PatrullaRepository;
import com.gessec.backend.modules.zona.service.ZonaService;
import com.gessec.backend.shared.exception.ResourceNotFoundException;
import com.gessec.backend.shared.exception.DomainException;
import com.gessec.backend.shared.utils.commonabstracts.AbstractService;
import com.gessec.backend.shared.cache.ListadoCacheService;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.hibernate.Hibernate;

import java.util.List;
import java.time.LocalDateTime;
import java.time.Clock;

@Service
public class IncidenciaServiceImpl
        extends AbstractService<IncidenciaEntity, IncidenciaDto, IncidenciaCreateDto, IncidenciaUpdateDto, Long>
        implements IncidenciaService {

    private final IncidenciaRepository incidenciaRepository;
    private final EventoRepository eventoRepository;
    private final ZonaService zonaService;
    private final PatrullaService patrullaService;
    private final PatrullaRepository patrullaRepository;
    private final ListadoCacheService cache;
    private final IncidenciaMapper incidenciaMapper;
    private final CuentaRepository cuentaRepository;
    private final Clock clock;

    private static final List<EstadoIncidencia> ESTADOS_ACTIVOS_PATRULLA =
            List.of(EstadoIncidencia.ASIGNADA, EstadoIncidencia.EN_LUGAR);

    public IncidenciaServiceImpl(IncidenciaRepository repository,
                                 IncidenciaMapper mapper,
                                 EventoRepository eventoRepository,
                                 ZonaService zonaService,
                                 PatrullaService patrullaService,
                                 PatrullaRepository patrullaRepository,
                                 ListadoCacheService cache,
                                 CuentaRepository cuentaRepository,
                                 Clock clock) {
        super(repository, mapper);
        this.incidenciaRepository = repository;
        this.eventoRepository = eventoRepository;
        this.zonaService = zonaService;
        this.patrullaService = patrullaService;
        this.patrullaRepository = patrullaRepository;
        this.cache = cache;
        this.incidenciaMapper = mapper;
        this.cuentaRepository = cuentaRepository;
        this.clock = clock;
    }

    @Override
    public void resolveRelations(IncidenciaCreateDto createDto, IncidenciaEntity entity) {
        if (incidenciaRepository.existsByEventoId(createDto.getEventoId())) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "Ya existe una incidencia asociada a este evento (activación).");
        }

        entity.setEvento(buscarEvento(createDto.getEventoId()));
        entity.setZona(zonaService.getEntityById(createDto.getZonaId()));

        if (createDto.getPatrullaId() != null) {
            entity.setPatrulla(patrullaService.getEntityById(createDto.getPatrullaId()));
        }

        if (entity.getAutoAsignada() == null) {
            entity.setAutoAsignada(false);
        }
        entity.setEstado(entity.getPatrulla() == null ? EstadoIncidencia.PENDIENTE : EstadoIncidencia.ASIGNADA);
    }

    @Override
    public void resolveRelations(List<IncidenciaCreateDto> createDtos, List<IncidenciaEntity> entities) {
        for (int i = 0; i < entities.size(); i++) {
            resolveRelations(createDtos.get(i), entities.get(i));
        }
    }

    @Override
    @Transactional
    public IncidenciaDto updateById(Long id, IncidenciaUpdateDto updateDto) {
        IncidenciaEntity actual = getEntityById(id);
        if (actual.getEstado() == EstadoIncidencia.RESUELTA || actual.getEstado() == EstadoIncidencia.CANCELADA) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "La incidencia está cerrada: no se permiten cambios.");
        }
        if (updateDto.getPatrullaId() != null) {
            patrullaRepository.findByIdForUpdate(updateDto.getPatrullaId())
                    .orElseThrow(() -> new ResourceNotFoundException("Patrulla", updateDto.getPatrullaId()));
            if (incidenciaRepository.existsByPatrullaIdAndEstadoInAndIdNot(
                    updateDto.getPatrullaId(), ESTADOS_ACTIVOS_PATRULLA, id)) {
                throw new DomainException(HttpStatus.CONFLICT,
                        "La patrulla acaba de ser asignada a otra incidencia. Actualice el listado y elija otra.");
            }
            actual.setEstado(EstadoIncidencia.ASIGNADA);
        }
        return super.updateById(id, updateDto);
    }

    @Override
    @Transactional
    public IncidenciaDto registrarLlegada(Long id) {
        IncidenciaEntity incidencia = bloquearActiva(id);
        if (incidencia.getPatrulla() == null) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "No se puede registrar la llegada sin una patrulla asignada.");
        }
        if (incidencia.getMomentoLlegadaLugar() == null) {
            incidencia.setMomentoLlegadaLugar(LocalDateTime.now(clock));
        }
        incidencia.setEstado(EstadoIncidencia.EN_LUGAR);
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    @Override
    @Transactional
    public IncidenciaDto resolver(Long id, ResolverIncidenciaDto comando, String username) {
        IncidenciaEntity incidencia = bloquearActiva(id);
        incidencia.setInformeResolucion(comando.informeResolucion().trim());
        incidencia.setMomentoResolucion(LocalDateTime.now(clock));
        incidencia.setResueltaPorCuenta(cuentaRepository.findByUsername(username)
                .orElseThrow(() -> new DomainException(HttpStatus.UNAUTHORIZED,
                        "La cuenta autenticada ya no existe.")));
        incidencia.setOrigenResolucion(comando.origen());
        incidencia.setEstado(EstadoIncidencia.RESUELTA);

        Object evento = Hibernate.unproxy(incidencia.getEvento());
        if (evento instanceof AlarmaActivaEntity activacion) {
            activacion.setEstadoActivacion(EstadoActivacion.RESUELTA);
        }
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    @Override
    @Transactional
    public IncidenciaDto asignarPatrulla(Long id, Long patrullaId) {
        IncidenciaEntity incidencia = bloquearActiva(id);
        var patrulla = patrullaRepository.findByIdForUpdate(patrullaId)
                .orElseThrow(() -> new ResourceNotFoundException("Patrulla", patrullaId));
        if (incidenciaRepository.existsByPatrullaIdAndEstadoInAndIdNot(
                patrullaId, ESTADOS_ACTIVOS_PATRULLA, id)) {
            throw new DomainException(HttpStatus.CONFLICT,
                    "La patrulla ya atiende otra incidencia activa.");
        }
        incidencia.setPatrulla(patrulla);
        incidencia.setEstado(EstadoIncidencia.ASIGNADA);
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    @Override
    @Transactional
    public IncidenciaDto cambiarPrioridad(Long id, TipoPrioridad prioridad) {
        IncidenciaEntity incidencia = bloquearActiva(id);
        incidencia.setPrioridad(prioridad);
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    @Override
    @Transactional
    public IncidenciaDto cancelar(Long id, String motivo, String username) {
        IncidenciaEntity incidencia = bloquearActiva(id);
        incidencia.setEstado(EstadoIncidencia.CANCELADA);
        incidencia.setInformeResolucion("Cancelada por " + username + ": " + motivo.trim());
        incidencia.setMomentoResolucion(LocalDateTime.now(clock));
        incidencia.setOrigenResolucion(com.gessec.backend.modules.incidencia.domain.OrigenResolucion.CENTRALITA);
        incidencia.setResueltaPorCuenta(cuentaRepository.findByUsername(username)
                .orElseThrow(() -> new DomainException(HttpStatus.UNAUTHORIZED,
                        "La cuenta autenticada ya no existe.")));
        cerrarActivacion(incidencia, EstadoActivacion.FALSA);
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    @Override
    @Transactional
    public IncidenciaDto reabrir(Long id) {
        IncidenciaEntity incidencia = incidenciaRepository.findByIdForUpdate(id)
                .orElseThrow(() -> new ResourceNotFoundException("Incidencia", id));
        if (incidencia.getEstado() != EstadoIncidencia.RESUELTA
                && incidencia.getEstado() != EstadoIncidencia.CANCELADA) {
            throw new DomainException(HttpStatus.CONFLICT, "La incidencia no está cerrada.");
        }
        incidencia.setEstado(incidencia.getPatrulla() == null
                ? EstadoIncidencia.PENDIENTE : EstadoIncidencia.ASIGNADA);
        incidencia.setMomentoResolucion(null);
        incidencia.setInformeResolucion(null);
        incidencia.setOrigenResolucion(null);
        incidencia.setResueltaPorCuenta(null);
        cerrarActivacion(incidencia, EstadoActivacion.EN_CURSO);
        afterMutation();
        return incidenciaMapper.toDto(incidencia);
    }

    private void cerrarActivacion(IncidenciaEntity incidencia, EstadoActivacion estado) {
        Object evento = Hibernate.unproxy(incidencia.getEvento());
        if (evento instanceof AlarmaActivaEntity activacion) activacion.setEstadoActivacion(estado);
    }

    private IncidenciaEntity bloquearActiva(Long id) {
        IncidenciaEntity incidencia = incidenciaRepository.findByIdForUpdate(id)
                .orElseThrow(() -> new ResourceNotFoundException("Incidencia", id));
        if (incidencia.getEstado() == EstadoIncidencia.RESUELTA
                || incidencia.getEstado() == EstadoIncidencia.CANCELADA) {
            throw new DomainException(HttpStatus.CONFLICT, "La incidencia ya está cerrada.");
        }
        return incidencia;
    }

    @Override
    public void resolveUpdateRelations(IncidenciaUpdateDto updateDto, IncidenciaEntity entity) {
        if (updateDto.getEventoId() != null) {
            entity.setEvento(buscarEvento(updateDto.getEventoId()));
        }
        if (updateDto.getZonaId() != null) {
            entity.setZona(zonaService.getEntityById(updateDto.getZonaId()));
        }
        if (updateDto.getPatrullaId() != null) {
            entity.setPatrulla(patrullaService.getEntityById(updateDto.getPatrullaId()));
        }
    }

    @Override
    public String entityName() {
        return "Incidencia";
    }

    @Override protected void afterMutation() {
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.INCIDENCIAS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.PATRULLAS);
        cache.invalidar(com.gessec.backend.shared.cache.ModuloCache.ACTIVACIONES);
    }

    private EventoEntity buscarEvento(Long eventoId) {
        return eventoRepository.findById(eventoId)
                .orElseThrow(() -> new ResourceNotFoundException("Evento", eventoId));
    }
}
