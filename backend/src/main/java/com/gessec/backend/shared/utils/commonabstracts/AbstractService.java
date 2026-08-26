package com.gessec.backend.shared.utils.commonabstracts;

import com.gessec.backend.shared.exception.ResourceNotFoundException;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import com.gessec.backend.shared.utils.commoninterfaces.MapperInterface;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.domain.PageRequest;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.security.core.Authentication;
import org.springframework.security.core.context.SecurityContextHolder;

import java.time.Instant;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;
import org.springframework.transaction.annotation.Transactional;
import com.gessec.backend.shared.audit.EntidadConBaja;
import com.gessec.backend.shared.audit.EstadoBajaDto;
import org.springframework.data.domain.PageImpl;

public abstract class AbstractService<ENTITY extends EntityInterface<ID>, DTO extends DataTransferObjectInterface<ID>, CREATE_DTO, UPDATE_DTO, ID>
        implements ServiceInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO, ID> {

    private final JpaRepository<ENTITY, ID> repository;
    private final MapperInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO> mapper;
    private static final int MAX_OPERACION_MASIVA = 200;

    public AbstractService(JpaRepository<ENTITY, ID> repository,
                           MapperInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO> mapper) {
        this.repository = repository;
        this.mapper = mapper;
    }

    @Override
    @Transactional
    public DTO create(CREATE_DTO createDto) {
        ENTITY entity = mapper.toEntityFromCreateDto(createDto);

        resolveRelations(createDto, entity);

        DTO resultado = mapper.toDto(repository.save(entity));
        afterMutation();
        return resultado;
    }


    @Override
    @Transactional
    public List<DTO> createList(List<CREATE_DTO> createDtos) {
        validarTamanoMasivo(createDtos);
        List<ENTITY> entityList = mapper.toEntityListFromCreateDtos(createDtos);

        resolveRelations(createDtos, entityList);

        List<DTO> resultado = mapper.toDtoList(repository.saveAll(entityList));
        afterMutation();
        return resultado;
    }


    @Override
    @Transactional(readOnly = true)
    public DTO getOneById(ID id) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (!estaEnAlta(entity)) throw new ResourceNotFoundException(entityName(), id);
        return mapper.toDto(entity);
    }


    @Override
    @Transactional(readOnly = true)
    public ENTITY getEntityById(ID id) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (!estaEnAlta(entity)) throw new ResourceNotFoundException(entityName(), id);
        return entity;
    }


    @Override
    @Transactional(readOnly = true)
    public List<DTO> getAll() {
        return repository.findAll(PageRequest.of(0, 1000)).stream()
                .filter(this::estaEnAlta)
                .map(mapper::toDto)
                .toList();
    }


    @Override
    @Transactional(readOnly = true)
    public Page<DTO> getPage(String busqueda, Pageable pageable) {
        if (busqueda != null && !busqueda.isBlank()) {
            throw new IllegalArgumentException(
                    "Este recurso no admite búsqueda genérica; use su endpoint de listado tipado");
        }
        List<DTO> activos = repository.findAll().stream().filter(this::estaEnAlta).map(mapper::toDto).toList();
        int inicio = Math.min((int) pageable.getOffset(), activos.size());
        int fin = Math.min(inicio + pageable.getPageSize(), activos.size());
        return new PageImpl<>(activos.subList(inicio, fin), pageable, activos.size());
    }


    @Override
    @Transactional
    public DTO updateById(ID id, UPDATE_DTO updateDto) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (!estaEnAlta(entity)) throw new ResourceNotFoundException(entityName(), id);

        mapper.updateEntityFromDto(updateDto, entity);

        resolveUpdateRelations(updateDto, entity);

        DTO resultado = mapper.toDto(repository.save(entity));
        afterMutation();
        return resultado;
    }


    @Override
    @Transactional
    public void deleteById(ID id) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (entity instanceof EntidadConBaja) {
            aplicarBaja(entity, "Baja solicitada desde una versión anterior del cliente");
            repository.save(entity);
        } else {
            repository.delete(entity);
        }
        afterMutation();
    }


    @Override
    @Transactional
    public void deleteByIds(List<ID> ids) {
        validarTamanoMasivo(ids);
        List<ENTITY> encontradas = repository.findAllById(ids);

        // comparo contra los ids DISTINTOS, por si vienen duplicados
        long idsPedidos = ids.stream().distinct().count();

        if (encontradas.size() != idsPedidos) {
            Set<ID> existentes = encontradas.stream()
                    .map(ENTITY::getId)
                    .collect(Collectors.toSet());

            List<ID> faltan = ids.stream()
                    .distinct()
                    .filter(id -> !existentes.contains(id))
                    .toList();

            throw new ResourceNotFoundException("No existen las "+entityName(),faltan);
        }

        if (encontradas.stream().allMatch(EntidadConBaja.class::isInstance)) {
            for (ENTITY entity : encontradas) {
                aplicarBaja(entity, "Baja masiva solicitada desde una versión anterior del cliente");
            }
            repository.saveAll(encontradas);
        } else {
            repository.deleteAll(encontradas);
        }
        afterMutation();
    }

    @Override
    @Transactional
    public void darDeBaja(ID id, String motivo) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        aplicarBaja(entity, motivo);
        repository.save(entity);
        afterMutation();
    }

    @Override
    @Transactional
    public void reactivar(ID id) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (!(entity instanceof EntidadConBaja baja)) {
            throw new IllegalArgumentException(entityName() + " no admite baja lógica");
        }
        baja.setEnAlta(true);
        baja.setFechaBaja(null);
        baja.setMotivoBaja(null);
        baja.setAutorBaja(null);
        repository.save(entity);
        afterMutation();
    }

    @Override
    @Transactional(readOnly = true)
    public List<DTO> getInactivos() {
        return repository.findAll().stream()
                .filter(entity -> entity instanceof EntidadConBaja baja && !baja.isEnAlta())
                .map(mapper::toDto)
                .toList();
    }


    @Override
    @Transactional(readOnly = true)
    public List<DTO> getByIds(List<ID> ids) {
        validarTamanoMasivo(ids);
        return repository.findAllById(ids).stream().filter(this::estaEnAlta).map(mapper::toDto).toList();
    }

    @Override
    @Transactional(readOnly = true)
    public EstadoBajaDto getEstadoBaja(ID id) {
        ENTITY entity = repository.findById(id)
                .orElseThrow(() -> new ResourceNotFoundException(entityName(), id));
        if (!(entity instanceof EntidadConBaja baja)) {
            throw new IllegalArgumentException(entityName() + " no admite baja lógica");
        }
        return new EstadoBajaDto(baja.isEnAlta(), baja.getFechaBaja(), baja.getMotivoBaja(), baja.getAutorBaja());
    }

    private static void validarTamanoMasivo(List<?> elementos) {
        if (elementos == null || elementos.isEmpty() || elementos.size() > MAX_OPERACION_MASIVA) {
            throw new IllegalArgumentException("La operación debe contener entre 1 y "
                    + MAX_OPERACION_MASIVA + " elementos");
        }
    }

    // hooks que cada service concreta
    public abstract void resolveRelations(CREATE_DTO dto, ENTITY entity);

    public abstract void resolveRelations(List<CREATE_DTO> createDtos, List<ENTITY> entities);

    public abstract void resolveUpdateRelations(UPDATE_DTO dto, ENTITY entity);

    public abstract String entityName();

    /** Hook para invalidar resúmenes cacheados después de una escritura. */
    protected void afterMutation() { }

    private boolean estaEnAlta(ENTITY entity) {
        return !(entity instanceof EntidadConBaja baja) || baja.isEnAlta();
    }

    private void aplicarBaja(ENTITY entity, String motivo) {
        if (!(entity instanceof EntidadConBaja baja)) {
            throw new IllegalArgumentException(entityName() + " no admite baja lógica");
        }
        String motivoNormalizado = motivo == null ? "" : motivo.trim();
        if (motivoNormalizado.isEmpty() || motivoNormalizado.length() > 500) {
            throw new IllegalArgumentException("El motivo de la baja es obligatorio y no puede superar 500 caracteres");
        }
        Authentication authentication = SecurityContextHolder.getContext().getAuthentication();
        String autor = authentication != null && authentication.isAuthenticated()
                ? authentication.getName() : "sistema";
        baja.setEnAlta(false);
        baja.setFechaBaja(Instant.now());
        baja.setMotivoBaja(motivoNormalizado);
        baja.setAutorBaja(autor);
    }
}
