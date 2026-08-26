package com.gessec.backend.modules.alarma.domain;


import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;
import org.hibernate.annotations.ColumnDefault;
import com.gessec.backend.shared.audit.EntidadConBaja;
import java.time.Instant;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "alarmas")
public class AlarmaEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "alarma_id_seq")
    @SequenceGenerator(
            name = "alarma_id_seq",
            sequenceName = "alarma_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Version
    @Column(name = "version", nullable = false)
    private Long version;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "zona_id", nullable = false)
    private ZonaEntity zona;

    @Enumerated(EnumType.STRING)
    //@JdbcTypeCode(SqlTypes.NAMED_ENUM) PARA CUANDO NO SE VAYA A CAMBIAR EL ENUM
    @Column(name = "tipo_alarma", nullable = false, length = 20)
    private TipoAlarma tipo;

    @Column(name = "activacion_manual", nullable = false)
    private Boolean activacionManual;

    @Column(name = "activa", nullable = false)
    @ColumnDefault("true")
    @Builder.Default
    private Boolean activa = true;

    @Column(name = "latitud")
    private Double latitud;


    @Column(name = "longitud")
    private Double longitud;

    // Estado registral independiente de `activa`, que controla si la alarma acepta eventos.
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
