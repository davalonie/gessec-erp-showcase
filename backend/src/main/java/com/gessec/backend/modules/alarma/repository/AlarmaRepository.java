package com.gessec.backend.modules.alarma.repository;

import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.dto.AlarmaEstadisticasDto;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface AlarmaRepository
        extends JpaRepository<AlarmaEntity, Long>, JpaSpecificationExecutor<AlarmaEntity> {

    @Query("""
            SELECT new com.gessec.backend.modules.alarma.dto.AlarmaEstadisticasDto(
                COUNT(a),
                COALESCE(SUM(CASE WHEN a.activa = true THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN a.activacionManual = true THEN 1L ELSE 0L END), 0L)
            )
            FROM AlarmaEntity a
            """)
    AlarmaEstadisticasDto calcularEstadisticas();

    @Query("""
            SELECT DISTINCT u.nombre
            FROM AlarmaEntity a
            JOIN a.zona z
            JOIN z.urbanizacion u
            ORDER BY u.nombre
            """)
    List<String> findNombresUrbanizaciones();

    @Query(value = """
            SELECT a.id FROM AlarmaEntity a
            JOIN a.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(a.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR (:tipoBusqueda IS NOT NULL AND a.tipo = :tipoBusqueda))
              AND (:urbanizacion = '' OR LOWER(u.nombre) = LOWER(:urbanizacion))
              AND (:tipo IS NULL OR a.tipo = :tipo)
              AND (:manual IS NULL OR a.activacionManual = :manual)
              AND (:activa IS NULL OR a.activa = :activa)
            """,
            countQuery = """
            SELECT COUNT(a) FROM AlarmaEntity a
            JOIN a.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(a.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR (:tipoBusqueda IS NOT NULL AND a.tipo = :tipoBusqueda))
              AND (:urbanizacion = '' OR LOWER(u.nombre) = LOWER(:urbanizacion))
              AND (:tipo IS NULL OR a.tipo = :tipo)
              AND (:manual IS NULL OR a.activacionManual = :manual)
              AND (:activa IS NULL OR a.activa = :activa)
            """)
    Page<Long> buscarIds(@Param("busqueda") String busqueda,
            @Param("urbanizacion") String urbanizacion, @Param("tipo") com.gessec.backend.modules.alarma.domain.TipoAlarma tipo,
            @Param("tipoBusqueda") com.gessec.backend.modules.alarma.domain.TipoAlarma tipoBusqueda,
            @Param("manual") Boolean manual, @Param("activa") Boolean activa, Pageable pageable);
}
