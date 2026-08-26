package com.gessec.backend.modules.turno.domain;


import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;

import java.time.LocalDate;
import java.time.LocalTime;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "turnos")
public class TurnoEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "turno_id_seq")
    @SequenceGenerator(
            name = "turno_id_seq",
            sequenceName = "turno_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Column(name = "fecha_inicio", nullable = false)
    private LocalDate fechaInicio;

    @Column(name = "hora_inicio", nullable = false)
    private LocalTime horaInicio;

    @Column(name = "hora_fin", nullable = false)
    private LocalTime horaFin;

    @Enumerated(EnumType.STRING)
    @Column(name = "tipo_de_turno", nullable = false, length = 20)
    private TipoTurno tipoDeTurno;

    @Column(name = "cantidad_actualizaciones_km")
    private Integer cantidadActualizacionesKm;

}
