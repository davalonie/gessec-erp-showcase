package com.gessec.backend.modules.urbanizacion.repository;

import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.time.LocalDateTime;

@Repository
public interface UrbanizacionRepository
        extends JpaRepository<UrbanizacionEntity, Long> {

    @Query(value = """
            SELECT EXISTS (
                SELECT 1 FROM patrullas p
                JOIN turnos t ON t.id = p.turno_id
                WHERE p.urbanizacion_id = :id AND p.en_alta = TRUE
                  AND (t.fecha_inicio
                       + CASE WHEN t.hora_fin <= t.hora_inicio THEN 1 ELSE 0 END
                       + t.hora_fin) > :ahora
            )
            """, nativeQuery = true)
    boolean tienePatrullasFuturas(@Param("id") Long id, @Param("ahora") LocalDateTime ahora);

    // Todas las que cumplen la búsqueda (ordenadas). El filtro por estado de contrato
    // y la paginación se resuelven en memoria porque el estado es derivado.
    @Query("""
            SELECT u FROM UrbanizacionEntity u
            WHERE (:patron IS NULL OR LOWER(u.nombre) LIKE :patron)
            ORDER BY u.id ASC
            """)
    List<UrbanizacionEntity> buscarTodas(@Param("patron") String patron);
}
