package com.gessec.backend.modules.evento.repository;

import com.gessec.backend.modules.evento.domain.EventoEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

@Repository
public interface EventoRepository
        extends JpaRepository<EventoEntity, Long> {
}
