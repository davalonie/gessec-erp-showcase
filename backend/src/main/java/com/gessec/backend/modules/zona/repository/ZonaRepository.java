package com.gessec.backend.modules.zona.repository;

import com.gessec.backend.modules.zona.domain.ZonaEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface ZonaRepository
        extends JpaRepository<ZonaEntity, Long> {

    List<ZonaEntity> findAllByUrbanizacionId(Long id);

}
