package com.gessec.backend.modules.zona.repository;

import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface ZonaComunRepository extends JpaRepository<ZonaComunEntity, Long> {

    List<ZonaComunEntity> findByUrbanizacionId(Long urbanizacionId);

    @Query("SELECT z.urbanizacion.id, COUNT(z) FROM ZonaComunEntity z WHERE z.urbanizacion.id IN :ids GROUP BY z.urbanizacion.id")
    List<Object[]> countByUrbanizacionIds(@Param("ids") List<Long> ids);
}
