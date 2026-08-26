package com.gessec.backend.modules.turno.domain;

import java.time.LocalTime;

public enum TipoTurno {
    MADRUGADA(LocalTime.MIDNIGHT, LocalTime.of(6, 0)),
    MANANA(LocalTime.of(6, 0), LocalTime.NOON),
    TARDE(LocalTime.NOON, LocalTime.of(18, 0)),
    NOCHE(LocalTime.of(18, 0), LocalTime.MIDNIGHT);

    private final LocalTime horaInicio;
    private final LocalTime horaFin;

    TipoTurno(LocalTime horaInicio, LocalTime horaFin) {
        this.horaInicio = horaInicio;
        this.horaFin = horaFin;
    }

    public LocalTime horaInicio() { return horaInicio; }
    public LocalTime horaFin() { return horaFin; }
}
