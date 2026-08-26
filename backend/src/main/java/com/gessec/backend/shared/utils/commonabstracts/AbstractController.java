package com.gessec.backend.shared.utils.commonabstracts;

import com.gessec.backend.shared.utils.commoninterfaces.ControllerInterface;
import com.gessec.backend.shared.utils.commoninterfaces.DataTransferObjectInterface;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import com.gessec.backend.shared.utils.commoninterfaces.ServiceInterface;
import com.gessec.backend.shared.utils.dto.PaginaSimple;
import org.springframework.data.domain.Pageable;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.servlet.support.ServletUriComponentsBuilder;

import java.net.URI;
import java.util.List;
import com.gessec.backend.shared.audit.BajaRequest;
import com.gessec.backend.shared.audit.EstadoBajaDto;

public abstract class AbstractController<ENTITY extends EntityInterface<ID>, DTO extends DataTransferObjectInterface<ID>, CREATE_DTO, UPDATE_DTO, ID>
        implements ControllerInterface<DTO, CREATE_DTO, UPDATE_DTO, ID> {

    private final ServiceInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO, ID> service;

    public AbstractController(ServiceInterface<ENTITY, DTO, CREATE_DTO, UPDATE_DTO, ID> service) {
        this.service = service;
    }

    @Override
    public ResponseEntity<DTO> create(CREATE_DTO createDto) {
        DTO saved = service.create(createDto);
        URI location = ServletUriComponentsBuilder.fromCurrentRequest()
                .path("/{id}").buildAndExpand(saved.getId()).toUri();
        return ResponseEntity.created(location).body(saved);
    }

    @Override
    public ResponseEntity<List<DTO>> createList(List<CREATE_DTO> createDtos) {
        List<DTO> dtosSaved = service.createList(createDtos);

        return ResponseEntity.status(HttpStatus.CREATED).body(dtosSaved);
    }

    @Override
    public ResponseEntity<DTO> readOneById(ID id) {
        return ResponseEntity.ok(service.getOneById(id));
    }

    @Override
    public ResponseEntity<List<DTO>> readAll() {
        return ResponseEntity.ok(service.getAll());
    }

    @Override
    public ResponseEntity<PaginaSimple<DTO>> readPage(String busqueda, Pageable pageable) {
        return ResponseEntity.ok(PaginaSimple.de(service.getPage(busqueda, pageable)));
    }

    @Override
    public ResponseEntity<DTO> updateById(ID id, UPDATE_DTO updateDto) {
        return ResponseEntity.ok(service.updateById(id, updateDto));
    }

    @Override
    public ResponseEntity<Void> deleteById(ID id) {
        service.deleteById(id);

        return ResponseEntity.noContent().build();
    }


    @Override
    public ResponseEntity<Void> deleteByIds(List<ID> ids) {
        service.deleteByIds(ids);

        return ResponseEntity.noContent().build();
    }

    @Override
    public ResponseEntity<List<DTO>> readByIds(List<ID> ids) {
        return ResponseEntity.ok(service.getByIds(ids));
    }

    @Override
    public ResponseEntity<Void> darDeBaja(ID id, BajaRequest request) {
        service.darDeBaja(id, request.motivo());
        return ResponseEntity.noContent().build();
    }

    @Override
    public ResponseEntity<Void> reactivar(ID id) {
        service.reactivar(id);
        return ResponseEntity.noContent().build();
    }

    @Override
    public ResponseEntity<List<DTO>> readInactivos() {
        return ResponseEntity.ok(service.getInactivos());
    }

    @Override
    public ResponseEntity<EstadoBajaDto> readEstadoBaja(ID id) {
        return ResponseEntity.ok(service.getEstadoBaja(id));
    }

}
