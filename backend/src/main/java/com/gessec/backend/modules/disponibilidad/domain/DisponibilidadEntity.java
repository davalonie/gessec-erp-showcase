package com.gessec.backend.modules.disponibilidad.domain;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.time.LocalDate;

@Data
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "disponibilidad")
public class DisponibilidadEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "disponibilidad_id_seq")
    @SequenceGenerator(
            name = "disponibilidad_id_seq",
            sequenceName = "disponibilidad_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Enumerated(EnumType.STRING)
    @Column(name = "tipo_disponibilidad", nullable = false, length = 20)
    private TipoDisponibilidad tipoDisponibilidad;

    @Column(name = "fecha_inicio", nullable = false)
    private LocalDate fechaInicio;

    @Column(name = "fecha_fin")
    private LocalDate fechaFin;

    @Column(name = "aprobada", nullable = false)
    private Boolean aprobada;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "empleado_id", nullable = false)
    private EmpleadoEntity empleado;

}
