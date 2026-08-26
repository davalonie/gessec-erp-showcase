package com.gessec.backend.modules.habilitacion.repository;

import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.time.LocalDate;

@Repository
public interface HabilitacionRepository
        extends JpaRepository<HabilitacionEntity, Long> {

    List<HabilitacionEntity> findAllByEmpleadoId(Long id);

    @Query("""
            SELECT h FROM HabilitacionEntity h
            WHERE h.empleado.id IN :ids
            AND h.fechaCaducidad = (
                SELECT MAX(h2.fechaCaducidad) FROM HabilitacionEntity h2
                WHERE h2.empleado.id = h.empleado.id
            )
            """)
    List<HabilitacionEntity> findUltimasPorEmpleados(@Param("ids") List<Long> ids);

    @Query("""
            SELECT h FROM HabilitacionEntity h
            JOIN FETCH h.empleado e
            WHERE e.enAlta = true
              AND h.fechaCaducidad BETWEEN :desde AND :hasta
            ORDER BY h.fechaCaducidad, e.apellidos, e.nombre, h.categoriaProfesional
            """)
    List<HabilitacionEntity> findProximasACaducar(
            @Param("desde") LocalDate desde,
            @Param("hasta") LocalDate hasta);
}
