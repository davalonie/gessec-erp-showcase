package com.gessec.backend.modules.empleado.domain;


import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;
import org.hibernate.annotations.CreationTimestamp;

import java.time.LocalDate;
import com.gessec.backend.shared.utils.IdentificadorNormalizer;
import com.gessec.backend.shared.audit.EntidadConBaja;
import java.time.Instant;

@Data
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "empleados")
public class EmpleadoEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "empleado_id_seq")
    @SequenceGenerator(
            name = "empleado_id_seq",
            sequenceName = "empleado_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Version
    @Column(name = "version", nullable = false)
    private Long version;

    @Column(name = "nif", nullable = false, length = 30)
    private String nif;

    @Column(name = "nombre", nullable = false, length = 30)
    private String nombre;

    @Column(name = "apellidos", nullable = false, length = 50)
    private String apellidos;

    @Column(name = "telefono", nullable = false, length = 30)
    private String telefono;

    @Column(name = "domicilio", nullable = false, length = 100)
    private String domicilio;

    @CreationTimestamp
    @Column(name = "fecha_alta_empresa", nullable = false)
    private LocalDate fechaAltaEmpresa;

    @Enumerated(EnumType.STRING)
    @Column(name = "tipo_empleado", nullable = false, length = 30)
    private TipoEmpleado tipoEmpleado;

    @OneToOne(mappedBy = "empleado", fetch = FetchType.LAZY)
    private CuentaEntity cuenta;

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
        nif = IdentificadorNormalizer.nif(nif);
        telefono = IdentificadorNormalizer.telefono(telefono);
    }

}
