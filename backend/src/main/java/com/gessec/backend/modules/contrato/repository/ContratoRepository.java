package com.gessec.backend.modules.contrato.repository;

import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;
import java.util.List;

@Repository
public interface ContratoRepository
        extends JpaRepository<ContratoEntity, Long> {

    List<ContratoEntity> findAllByUrbanizacionId(Long id);

    @Query("SELECT c FROM ContratoEntity c WHERE c.urbanizacion.id IN :ids ORDER BY c.fechaFin DESC")
    List<ContratoEntity> findByUrbanizacionIds(@Param("ids") List<Long> ids);

    /** Nº de urbanizaciones con al menos un contrato vigente hoy. */
    @Query("""
            SELECT COUNT(DISTINCT c.urbanizacion.id) FROM ContratoEntity c
            WHERE c.fechaContratacion <= :hoy AND c.fechaFin >= :hoy
            """)
    long contarUrbanizacionesConContratoVigente(@Param("hoy") LocalDate hoy);

    @Query("""
            SELECT c FROM ContratoEntity c JOIN FETCH c.urbanizacion
            WHERE c.fechaContratacion <= :fecha AND c.fechaFin >= :fecha
            ORDER BY c.urbanizacion.id, c.fechaFin DESC
            """)
    List<ContratoEntity> findVigentesEn(@Param("fecha") LocalDate fecha);
}
