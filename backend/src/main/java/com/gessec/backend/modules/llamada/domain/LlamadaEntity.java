package com.gessec.backend.modules.llamada.domain;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.evento.domain.EventoEntity;
import com.gessec.backend.modules.residente.domain.ResidenteEntity;
import jakarta.persistence.*;
import lombok.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Entity
@Table(name = "llamadas")
public class LlamadaEntity
        extends EventoEntity {

    // id y momento se heredan de EventoEntity.

    // El operador que atendió la llamada es un empleado (tipoEmpleado = OPERADOR).
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "operador_id")
    private EmpleadoEntity operador;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "residente_id")
    private ResidenteEntity residente;

    @Column(name = "telefono", nullable = false, length = 20)
    private String telefono;

    @Column(name = "descripcion", length = 250)
    private String descripcion;

    @Column(name = "notificante", length = 120)
    private String notificante;

    // Duración de la llamada en segundos.
    @Column(name = "duracion", nullable = false)
    private Integer duracion;

}
