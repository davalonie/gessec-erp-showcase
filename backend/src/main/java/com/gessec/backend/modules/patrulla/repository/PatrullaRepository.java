package com.gessec.backend.modules.patrulla.repository;

import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.jpa.repository.Lock;
import org.springframework.data.repository.query.Param;
import jakarta.persistence.LockModeType;
import java.util.Optional;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;
import java.util.List;

@Repository
public interface PatrullaRepository
        extends JpaRepository<PatrullaEntity, Long>, JpaSpecificationExecutor<PatrullaEntity> {

    List<PatrullaEntity> findByTurnoId(Long turnoId);

    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("SELECT p FROM PatrullaEntity p WHERE p.id = :id")
    Optional<PatrullaEntity> findByIdForUpdate(@Param("id") Long id);

    // Cargamos jefe y vigilantes en la propia consulta para poder comprobar
    // solapamientos de empleados fuera de una sesión abierta.
    @EntityGraph(attributePaths = {"vigilanteJefe", "vigilantes", "vehiculo", "turno", "urbanizacion"})
    List<PatrullaEntity> findByTurnoFechaInicio(LocalDate fechaInicio);

    @EntityGraph(attributePaths = {"vigilanteJefe", "vigilantes", "vehiculo", "turno", "urbanizacion"})
    List<PatrullaEntity> findByEnAltaTrueAndTurnoFechaInicioBetween(LocalDate desde, LocalDate hasta);

    // Trae todas las patrullas con sus relaciones (jefe, vigilantes, vehículo, turno,
    // urbanización) en UNA sola consulta (LEFT JOIN vía EntityGraph), evitando N+1.
    @EntityGraph(attributePaths = {"vigilanteJefe", "vigilantes", "vehiculo", "turno", "urbanizacion"})
    @Query("SELECT p FROM PatrullaEntity p ORDER BY p.id ASC")
    List<PatrullaEntity> findAllConRelaciones();

    @EntityGraph(attributePaths = {"vigilanteJefe", "vigilantes", "vehiculo", "turno", "urbanizacion"})
    @Query("SELECT DISTINCT p FROM PatrullaEntity p WHERE p.id IN :ids")
    List<PatrullaEntity> findAllConRelacionesByIdIn(@Param("ids") List<Long> ids);

}
