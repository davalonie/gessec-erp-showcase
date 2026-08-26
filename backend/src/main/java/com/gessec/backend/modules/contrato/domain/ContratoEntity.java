package com.gessec.backend.modules.contrato.domain;

import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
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
@Table(name = "contratos")
public class ContratoEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "contrato_id_seq")
    @SequenceGenerator(
            name = "contrato_id_seq",
            sequenceName = "contrato_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Version
    @Column(name = "version", nullable = false)
    private Long version;

    @Column(name = "num_min_patrullas_semanales", nullable = false)
    private Integer numMinPatrullasSemanales;

    @Column(name = "tiempo_respuesta", nullable = false)
    private Integer tiempoRespuesta;

    @Column(name = "penalizacion_economica", nullable = false)
    private Double penalizacionEconomica;

    @Column(name = "fecha_contratacion", nullable = false)
    private LocalDate fechaContratacion;

    @Column(name = "fecha_fin", nullable = false)
    private LocalDate fechaFin;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "urbanizacion_id", nullable = false)
    private UrbanizacionEntity urbanizacion;

}
