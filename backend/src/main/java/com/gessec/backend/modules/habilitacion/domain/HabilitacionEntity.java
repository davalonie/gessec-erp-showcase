package com.gessec.backend.modules.habilitacion.domain;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.time.LocalDate;

@Data
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "habilitaciones")
public class HabilitacionEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "habilitacion_id_seq")
    @SequenceGenerator(
            name = "habilitacion_id_seq",
            sequenceName = "habilitacion_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Column(name = "fecha_obtencion", nullable = false)
    private LocalDate fechaObtencion;

    @Column(name = "fecha_caducidad", nullable = false)
    private LocalDate fechaCaducidad;

    @Column(name = "categoria_profesional", nullable = false, length = 50)
    private String categoriaProfesional;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "empleado_id", nullable = false)
    private EmpleadoEntity empleado;

}
