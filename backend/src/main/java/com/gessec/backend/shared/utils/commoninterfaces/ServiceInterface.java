package com.gessec.backend.shared.utils.commoninterfaces;

import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import com.gessec.backend.shared.audit.EstadoBajaDto;
import java.util.Optional;


public interface ServiceInterface<ENTITY extends EntityInterface<ID>, DTO extends DataTransferObjectInterface<ID>, CREATE_DTO, UPDATE_DTO, ID> {

    @Transactional
    DTO create(CREATE_DTO createDto);

    @Transactional
    List<DTO> createList(List<CREATE_DTO> createDtos);

    @Transactional(readOnly = true)
    DTO getOneById(ID id);

    @Transactional(readOnly = true)
    ENTITY getEntityById(ID id);

    @Transactional(readOnly = true)
    List<DTO> getAll();

    @Transactional(readOnly = true)
    Page<DTO> getPage(String busqueda, Pageable pageable);

    @Transactional
    DTO updateById(ID id, UPDATE_DTO updateDto);

    @Transactional
    void deleteById(ID id);

    @Transactional
    void deleteByIds(List<ID> ids);

    void darDeBaja(ID id, String motivo);

    void reactivar(ID id);

    List<DTO> getInactivos();

    EstadoBajaDto getEstadoBaja(ID id);

    @Transactional(readOnly = true)
    List<DTO> getByIds(List<ID> ids);
}
