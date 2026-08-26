package com.gessec.backend.modules.actualizacionkilometraje.repository;

import com.gessec.backend.modules.actualizacionkilometraje.domain.ActualizacionKilometrajeEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface ActualizacionKilometrajeRepository
        extends JpaRepository<ActualizacionKilometrajeEntity, Long> {

    List<ActualizacionKilometrajeEntity> findByTurnoId(Long turnoId);

}
