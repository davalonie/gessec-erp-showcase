package com.gessec.backend.modules.incidencia.domain;

import com.gessec.backend.modules.evento.domain.EventoEntity;
import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.zona.domain.ZonaEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "incidencias")
public class IncidenciaEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "incidencia_id_seq")
    @SequenceGenerator(
            name = "incidencia_id_seq",
            sequenceName = "incidencia_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Version
    @Column(name = "version", nullable = false)
    private Long version;

    // Evento que origina la incidencia (una llamada o una activación de alarma).
    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "evento_id", nullable = false)
    private EventoEntity evento;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "zona_id", nullable = false)
    private ZonaEntity zona;

    // Patrulla que atiende la incidencia (puede estar sin asignar).
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "patrulla_id")
    private PatrullaEntity patrulla;

    @Enumerated(EnumType.STRING)
    @Column(name = "tipo", nullable = false, length = 30)
    private TipoIncidencia tipo;

    @Enumerated(EnumType.STRING)
    @Column(name = "prioridad", length = 10)
    private TipoPrioridad prioridad = TipoPrioridad.MEDIA;

    @Column(name = "descripcion", length = 250)
    private String descripcion;

    @Column(name = "descripcion_zona", length = 250)
    private String descripcionZona;

    @Column(name = "auto_asignada", nullable = false)
    private Boolean autoAsignada;

    @Column(name = "momento_aceptacion_alerta")
    private LocalDateTime momentoAceptacionAlerta;

    @Column(name = "momento_llegada_lugar")
    private LocalDateTime momentoLlegadaLugar;

    @Enumerated(EnumType.STRING)
    @Column(name = "estado", nullable = false, length = 20)
    private EstadoIncidencia estado = EstadoIncidencia.PENDIENTE;

    @Column(name = "momento_resolucion")
    private LocalDateTime momentoResolucion;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "resuelta_por_cuenta_id")
    private CuentaEntity resueltaPorCuenta;

    @Enumerated(EnumType.STRING)
    @Column(name = "origen_resolucion", length = 20)
    private OrigenResolucion origenResolucion;

    @Column(name = "informe_resolucion", length = 2000)
    private String informeResolucion;

}
