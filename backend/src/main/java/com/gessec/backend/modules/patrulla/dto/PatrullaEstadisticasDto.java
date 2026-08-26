package com.gessec.backend.modules.patrulla.dto;

/**
 * Totales globales de patrullas (toda la BD). Estado derivado del turno + incidencias
 * abiertas: futuras (turno futuro), enServicioLibre (turno en curso sin incidencia
 * abierta), enServicioOcupado (turno en curso con incidencia abierta), caducadas
 * (turno pasado). Turnos con {@code horaFin < horaInicio} cruzan medianoche.
 */
public record PatrullaEstadisticasDto(
        long total,
        long futuras,
        long enServicioLibre,
        long enServicioOcupado,
        long caducadas) {
}
