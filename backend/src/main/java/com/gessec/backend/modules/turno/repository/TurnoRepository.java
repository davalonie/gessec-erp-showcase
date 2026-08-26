package com.gessec.backend.modules.turno.repository;

import com.gessec.backend.modules.turno.domain.TurnoEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import com.gessec.backend.modules.turno.domain.TipoTurno;
import org.springframework.data.jpa.repository.Modifying;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.data.jpa.repository.Lock;
import jakarta.persistence.LockModeType;

@Repository
public interface TurnoRepository
        extends JpaRepository<TurnoEntity, Long> {
    List<TurnoEntity> findByFechaInicioOrderById(LocalDate fechaInicio);
    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("SELECT t FROM TurnoEntity t WHERE t.fechaInicio = :fecha AND t.tipoDeTurno = :tipo")
    Optional<TurnoEntity> findByFechaInicioAndTipoDeTurnoForUpdate(
            @Param("fecha") LocalDate fechaInicio, @Param("tipo") TipoTurno tipoDeTurno);

    @Modifying
    @Query(value = """
            INSERT INTO turnos(id, fecha_inicio, hora_inicio, hora_fin, tipo_de_turno)
            VALUES (nextval('turno_id_seq'), :fecha, :horaInicio, :horaFin, :tipo)
            ON CONFLICT (fecha_inicio, tipo_de_turno) DO NOTHING
            """, nativeQuery = true)
    int insertarSiNoExiste(@Param("fecha") LocalDate fecha,
                           @Param("horaInicio") java.time.LocalTime horaInicio,
                           @Param("horaFin") java.time.LocalTime horaFin,
                           @Param("tipo") String tipo);
}
