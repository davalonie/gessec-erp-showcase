package com.gessec.backend.modules.disponibilidad.repository;

import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;
import java.util.List;

@Repository
public interface DisponibilidadRepository
        extends JpaRepository<DisponibilidadEntity, Long> {

    List<DisponibilidadEntity> findAllByEmpleadoId(Long id);

    @Query("""
            SELECT d FROM DisponibilidadEntity d
            WHERE d.empleado.id IN :ids
            AND d.tipoDisponibilidad <> :excluir
            AND d.fechaInicio <= :hoy
            AND (d.fechaFin IS NULL OR d.fechaFin >= :hoy)
            """)
    List<DisponibilidadEntity> findActivasPorEmpleados(
            @Param("ids") List<Long> ids,
            @Param("hoy") LocalDate hoy,
            @Param("excluir") TipoDisponibilidad excluir);
}
