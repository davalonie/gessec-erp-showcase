package com.gessec.backend.modules.vehiculos.repository;

import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.stereotype.Repository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.time.LocalDateTime;

@Repository
public interface VehiculoRepository
        extends JpaRepository<VehiculoEntity, Long>, JpaSpecificationExecutor<VehiculoEntity> {

    @Query(value = """
            SELECT EXISTS (
                SELECT 1 FROM patrullas p
                JOIN turnos t ON t.id = p.turno_id
                WHERE p.vehiculo_id = :id AND p.en_alta = TRUE
                  AND (t.fecha_inicio
                       + CASE WHEN t.hora_fin <= t.hora_inicio THEN 1 ELSE 0 END
                       + t.hora_fin) > :ahora
            )
            """, nativeQuery = true)
    boolean tienePatrullasFuturas(@Param("id") Long id, @Param("ahora") LocalDateTime ahora);
}
