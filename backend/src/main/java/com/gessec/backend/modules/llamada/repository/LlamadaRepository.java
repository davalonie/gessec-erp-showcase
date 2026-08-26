package com.gessec.backend.modules.llamada.repository;

import com.gessec.backend.modules.llamada.domain.LlamadaEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.data.jpa.repository.Query;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface LlamadaRepository
        extends JpaRepository<LlamadaEntity, Long>, JpaSpecificationExecutor<LlamadaEntity> {

    @Query("""
            SELECT COUNT(l),
                   COALESCE(SUM(CASE WHEN l.duracion > 0 THEN l.duracion ELSE 0 END), 0),
                   COALESCE(SUM(CASE WHEN l.duracion > 0 THEN 1 ELSE 0 END), 0)
            FROM LlamadaEntity l
            """)
    java.util.List<Object[]> calcularTotales();

    @Query("""
            SELECT DISTINCT CONCAT(e.nombre, ' ', e.apellidos)
            FROM LlamadaEntity l
            JOIN l.operador e
            ORDER BY CONCAT(e.nombre, ' ', e.apellidos)
            """)
    List<String> findNombresOperadores();
}
