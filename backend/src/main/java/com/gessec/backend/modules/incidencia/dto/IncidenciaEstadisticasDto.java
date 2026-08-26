package com.gessec.backend.modules.incidencia.dto;

/**
 * Totales globales de incidencias calculados a partir del estado persistido.
 */
public record IncidenciaEstadisticasDto(
        long total, long abiertas, long enAtencion, long resueltas, long prioridadAlta) {
}
