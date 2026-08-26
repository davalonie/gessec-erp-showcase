package com.gessec.backend.modules.alarma.dto;

/** Totales globales de alarmas (toda la BD). inactivas/automaticas son derivados. */
public record AlarmaEstadisticasDto(long total, long activas, long manuales) {

    public long inactivas() {
        return total - activas;
    }

    public long automaticas() {
        return total - manuales;
    }
}
