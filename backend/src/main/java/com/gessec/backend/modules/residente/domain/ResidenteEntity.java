package com.gessec.backend.modules.residente.domain;

import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;
import com.gessec.backend.shared.utils.IdentificadorNormalizer;
import com.gessec.backend.shared.audit.EntidadConBaja;
import java.time.Instant;

@Data
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "residentes")
public class ResidenteEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "residente_id_seq")
    @SequenceGenerator(
            name = "residente_id_seq",
            sequenceName = "residente_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Column(name = "nif", nullable = false, length = 30)
    private String nif;

    @Column(name = "nombre", nullable = false, length = 30)
    private String nombre;

    @Column(name = "apellidos", nullable = false, length = 50)
    private String apellidos;

    @Column(name = "telefono", nullable = false, length = 30)
    private String telefono;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "residencia_id",nullable = false)
    private ResidenciaEntity residencia;

    @Column(name = "en_alta", nullable = false)
    private boolean enAlta = true;
    @Column(name = "fecha_baja")
    private Instant fechaBaja;
    @Column(name = "motivo_baja", length = 500)
    private String motivoBaja;
    @Column(name = "autor_baja", length = 100)
    private String autorBaja;

    @PrePersist @PreUpdate
    void normalizarIdentificadores() {
        nif = IdentificadorNormalizer.nif(nif);
        telefono = IdentificadorNormalizer.telefono(telefono);
    }


}
