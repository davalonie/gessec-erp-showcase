package com.gessec.backend.modules.llamada.dto;

/**
 * Totales globales de llamadas (toda la BD). El backend no modela el estado de la
 * llamada todavía (todas cuentan como atendidas); se expone total y duración media.
 */
public record LlamadaEstadisticasDto(long total, long duracionMediaSegundos) {
}
