package com.gessec.backend.modules.urbanizacion.domain;


import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;
import com.gessec.backend.shared.audit.EntidadConBaja;
import java.time.Instant;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "urbanizaciones")
public class UrbanizacionEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "urbanizacion_id_seq")
    @SequenceGenerator(
            name = "urbanizacion_id_seq",
            sequenceName = "urbanizacion_id_seq",
            allocationSize = 1
    )
    private Long id;


    @Column(name = "nombre", nullable = false, unique = true)
    private String nombre;

    @Column(name = "en_alta", nullable = false)
    @Builder.Default
    private boolean enAlta = true;
    @Column(name = "fecha_baja")
    private Instant fechaBaja;
    @Column(name = "motivo_baja", length = 500)
    private String motivoBaja;
    @Column(name = "autor_baja", length = 100)
    private String autorBaja;

}
