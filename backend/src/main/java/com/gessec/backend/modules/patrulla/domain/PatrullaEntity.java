package com.gessec.backend.modules.patrulla.domain;


import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.*;

import java.util.ArrayList;
import java.util.List;
import java.time.Instant;
import com.gessec.backend.shared.audit.EntidadConBaja;


@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "patrullas")
public class PatrullaEntity
        implements EntityInterface<Long>, EntidadConBaja {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "patrulla_id_seq")
    @SequenceGenerator(
            name = "patrulla_id_seq",
            sequenceName = "patrulla_id_seq",
            allocationSize = 1
    )
    private Long id;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "vehiculo_id", nullable = false)
    private VehiculoEntity vehiculo;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "turno_id", nullable = false)
    private TurnoEntity turno;

    // Urbanización que cubre la patrulla en ese turno (para el cuadrante).
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "urbanizacion_id", nullable = false)
    private UrbanizacionEntity urbanizacion;

    // Una patrulla la forman varios vigilantes; el jefe es obligatorio (mínimo uno).
    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "vigilante_jefe_id", nullable = false)
    private EmpleadoEntity vigilanteJefe;

    // Resto de vigilantes de la patrulla (además del jefe).
    @ManyToMany(fetch = FetchType.LAZY)
    @JoinTable(
            name = "patrulla_vigilantes",
            joinColumns = @JoinColumn(name = "patrulla_id"),
            inverseJoinColumns = @JoinColumn(name = "vigilante_id")
    )
    @Builder.Default
    private List<EmpleadoEntity> vigilantes = new ArrayList<>();

    // ubicaciónActual (CoordenadaGPS)
    @Column(name = "latitud")
    private Double latitud;

    @Column(name = "longitud")
    private Double longitud;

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
