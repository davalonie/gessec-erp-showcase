package com.gessec.backend.shared.utils.commoninterfaces;

import com.gessec.backend.shared.utils.dto.PaginaSimple;
import io.swagger.v3.oas.annotations.Operation;
import jakarta.validation.Valid;
import jakarta.validation.constraints.NotEmpty;
import jakarta.validation.constraints.NotNull;
import org.springframework.data.domain.Pageable;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import com.gessec.backend.shared.audit.BajaRequest;
import com.gessec.backend.shared.audit.EstadoBajaDto;

public interface ControllerInterface<DTO extends DataTransferObjectInterface<ID>, CREATE_DTO, UPDATE_DTO, ID> {

    @Operation(summary = "Crear un recurso", description = "Crea un recurso a partir de los datos recibidos y devuelve el recurso persistido.")
    @PostMapping
    ResponseEntity<DTO> create(@Valid @RequestBody CREATE_DTO createDto);

    @Operation(summary = "Crear varios recursos", description = "Crea en una sola petición todos los recursos incluidos en la lista.")
    @PostMapping("/batch")
    ResponseEntity<List<DTO>> createList(
            @NotEmpty(message = "La lista no puede estar vacía")
            @RequestBody List<@Valid @NotNull CREATE_DTO> createDtos);

    @Operation(summary = "Consultar un recurso", description = "Devuelve el recurso identificado por su ID.")
    @GetMapping("/{id}")
    ResponseEntity<DTO> readOneById(@PathVariable ID id);

    @Operation(summary = "Listar todos los recursos", description = "Devuelve todos los recursos disponibles sin paginación.")
    @GetMapping
    ResponseEntity<List<DTO>> readAll();

    @Operation(summary = "Listar recursos paginados", description = "Devuelve una página de recursos y permite aplicar una búsqueda de texto opcional.")
    @GetMapping("/paginado")
    ResponseEntity<PaginaSimple<DTO>> readPage(@RequestParam(required = false) String busqueda, Pageable pageable);

    @Operation(summary = "Actualizar un recurso", description = "Actualiza parcialmente el recurso identificado por su ID y devuelve su estado actualizado.")
    @PatchMapping("/{id}")
    ResponseEntity<DTO> updateById(@PathVariable ID id, @Valid @RequestBody UPDATE_DTO updateDto);

    @Operation(summary = "Eliminar un recurso", description = "Elimina el recurso identificado por su ID.")
    @DeleteMapping("/{id}")
    ResponseEntity<Void> deleteById(@PathVariable ID id);

    @Operation(summary = "Eliminar varios recursos", description = "Elimina todos los recursos cuyos identificadores se incluyen en el cuerpo de la petición.")
    @DeleteMapping("/batch/by-ids")
    ResponseEntity<Void> deleteByIds(
            @NotEmpty(message = "La lista de identificadores no puede estar vacía")
            @RequestBody List<@NotNull ID> ids);

    @Operation(summary = "Consultar varios recursos", description = "Devuelve los recursos correspondientes a los identificadores incluidos en el cuerpo de la petición.")
    @GetMapping("/batch/by-ids")
    ResponseEntity<List<DTO>> readByIds(
            @NotEmpty(message = "La lista de identificadores no puede estar vacía")
            @RequestBody List<@NotNull ID> ids);

    @Operation(summary = "Dar de baja", description = "Desactiva el recurso conservando su historial y auditoría.")
    @PatchMapping("/{id}/baja")
    ResponseEntity<Void> darDeBaja(@PathVariable ID id, @Valid @RequestBody BajaRequest request);

    @Operation(summary = "Reactivar", description = "Reactiva un recurso previamente dado de baja.")
    @PatchMapping("/{id}/reactivar")
    ResponseEntity<Void> reactivar(@PathVariable ID id);

    @Operation(summary = "Consultar bajas", description = "Lista los recursos dados de baja para su consulta o reactivación.")
    @GetMapping("/inactivos")
    ResponseEntity<List<DTO>> readInactivos();

    @Operation(summary = "Consultar estado de baja", description = "Devuelve estado, fecha, motivo y autor de la baja.")
    @GetMapping("/{id}/estado-baja")
    ResponseEntity<EstadoBajaDto> readEstadoBaja(@PathVariable ID id);
}
