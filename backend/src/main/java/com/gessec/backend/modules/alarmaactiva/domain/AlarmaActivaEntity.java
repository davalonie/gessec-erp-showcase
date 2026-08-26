package com.gessec.backend.modules.alarmaactiva.domain;

import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.evento.domain.EventoEntity;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import org.hibernate.annotations.ColumnDefault;

import java.time.LocalDateTime;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "alarmas_activas")
public class AlarmaActivaEntity
        extends EventoEntity {

    // id y momento se heredan de EventoEntity.

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "alarma_id", nullable = false)
    private AlarmaEntity alarma;


    // Si el enum se congela (sin más cambios), se puede pasar a enum nativo de Postgres:
    // @JdbcTypeCode(SqlTypes.NAMED_ENUM)
    @Enumerated(EnumType.STRING)
    @Column(name = "estado_activacion", nullable = false, length = 20)
    @ColumnDefault("'RECIBIDA'")
    private EstadoActivacion estadoActivacion = EstadoActivacion.RECIBIDA;

    @Column(name = "ultimo_disparo", nullable = false)
    private LocalDateTime ultimoDisparo;


    @PrePersist
    public void prePersist() {
        LocalDateTime ahora = LocalDateTime.now();

        if (estadoActivacion == null) {
            estadoActivacion = EstadoActivacion.RECIBIDA;
        }
        if (getMomento() == null) {
            setMomento(ahora);
        }
        if (ultimoDisparo == null) {
            ultimoDisparo = getMomento();
        }
    }
}
