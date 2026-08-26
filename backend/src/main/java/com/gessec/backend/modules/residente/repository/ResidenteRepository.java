package com.gessec.backend.modules.residente.repository;

import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;

@Repository
public interface ResidenteRepository
        extends JpaRepository<ResidenteEntity, Long> {

    @Query(value = "select * from residentes where regexp_replace(telefono, '[^0-9]', '', 'g') = :telefono",
            nativeQuery = true)
    List<ResidenteEntity> findByTelefonoNormalizado(@Param("telefono") String telefono);
}
