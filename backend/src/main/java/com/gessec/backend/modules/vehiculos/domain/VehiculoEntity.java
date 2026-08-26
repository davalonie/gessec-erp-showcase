package com.gessec.backend.modules.vehiculos.domain;


import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;

import java.time.LocalDate;
import com.gessec.backend.shared.utils.IdentificadorNormalizer;
import com.gessec.backend.shared.audit.EntidadConBaja;
import java.time.Instant;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "vehiculos")
public class VehiculoEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "vehiculo_id_seq")
    @SequenceGenerator(
            name = "vehiculo_id_seq",
            sequenceName = "vehiculo_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Version
    @Column(name = "version", nullable = false)
    private Long version;

    @Column(name = "matricula", nullable = false, length = 7)
    private String matricula;

    @Column(name = "fecha_matriculacion")
    private LocalDate fechaMatriculacion;

    @Column(name = "marca", nullable = false, length = 20)
    private String marca;

    @Column(name = "modelo", nullable = false, length = 20)
    private String modelo;

    @Column(name = "detalles", length = 200)
    private String detalles;

    @Column(name = "en_alta", nullable = false)
    @Builder.Default
    private boolean enAlta = true;
    @Column(name = "fecha_baja")
    private Instant fechaBaja;
    @Column(name = "motivo_baja", length = 500)
    private String motivoBaja;
    @Column(name = "autor_baja", length = 100)
    private String autorBaja;

    @PrePersist @PreUpdate
    void normalizarIdentificadores() {
        matricula = IdentificadorNormalizer.matricula(matricula);
    }
}
