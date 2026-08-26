package com.gessec.backend.modules.zona.repository;

import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface ResidenciaRepository extends JpaRepository<ResidenciaEntity, Long> {

    List<ResidenciaEntity> findByUrbanizacionId(Long urbanizacionId);

    @Query("SELECT r.urbanizacion.id, COUNT(r) FROM ResidenciaEntity r WHERE r.urbanizacion.id IN :ids GROUP BY r.urbanizacion.id")
    List<Object[]> countByUrbanizacionIds(@Param("ids") List<Long> ids);
}
