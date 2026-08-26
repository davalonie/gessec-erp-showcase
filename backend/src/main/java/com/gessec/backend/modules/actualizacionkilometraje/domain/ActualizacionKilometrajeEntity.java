package com.gessec.backend.modules.actualizacionkilometraje.domain;


import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;
import org.hibernate.annotations.ColumnDefault;

import java.time.LocalDateTime;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "actualizaciones_kilometraje")
public class ActualizacionKilometrajeEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "actualizacion_kilometraje_id_seq")
    @SequenceGenerator(
            name = "actualizacion_kilometraje_id_seq",
            sequenceName = "actualizacion_kilometraje_id_seq",
            allocationSize = 1
    )
    private Long id;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "turno_id", nullable = false)
    private TurnoEntity turno;

    @Column(name = "kilometros", nullable = false)
    private Integer kilometros;

    @Column(name = "momento", nullable = false)
    private LocalDateTime momento;

    @Column(name = "incidencia", nullable = false)
    @ColumnDefault("false")
    @Builder.Default
    private Boolean incidencia = false;

}
