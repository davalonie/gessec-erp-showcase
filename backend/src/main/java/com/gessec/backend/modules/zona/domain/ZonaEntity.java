package com.gessec.backend.modules.zona.domain;


import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;
import lombok.experimental.SuperBuilder;
import org.hibernate.annotations.ConcreteProxy;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@SuperBuilder
@Entity
@Table(name = "zonas")
@Inheritance(strategy = InheritanceType.JOINED)
@ConcreteProxy
public abstract class ZonaEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "zona_id_seq")
    @SequenceGenerator(
            name = "zona_id_seq",
            sequenceName = "zona_id_seq",
            allocationSize = 1
    )
    private Long id;


    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "urbanizacion_id", nullable = false)
    private UrbanizacionEntity urbanizacion;

    /** Discriminador persistido que permite verificar el modelo JOINED en la BD. */
    @Setter(AccessLevel.NONE)
    @Column(name = "tipo_zona", nullable = false, length = 12, updatable = false)
    private String tipoZona;

    @PrePersist
    void asignarTipoZona() {
        tipoZona = switch (this) {
            case ResidenciaEntity ignored -> "RESIDENCIA";
            case ZonaComunEntity ignored -> "COMUN";
            default -> throw new IllegalStateException("Subtipo de zona no soportado");
        };
    }

}
