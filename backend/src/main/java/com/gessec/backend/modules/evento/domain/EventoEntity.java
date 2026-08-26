package com.gessec.backend.modules.evento.domain;

import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

/**
 * Supertipo de los eventos del sistema (herencia JOINED, como Zona). Sus
 * subtipos son la llamada y la activación de alarma. Una incidencia se origina
 * a partir de un evento.
 */
@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "eventos")
@Inheritance(strategy = InheritanceType.JOINED)
public abstract class EventoEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "evento_id_seq")
    @SequenceGenerator(
            name = "evento_id_seq",
            sequenceName = "evento_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Column(name = "momento", nullable = false)
    private LocalDateTime momento;

}
