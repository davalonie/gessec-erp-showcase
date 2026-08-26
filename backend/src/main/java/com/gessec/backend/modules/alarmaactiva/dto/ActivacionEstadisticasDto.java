package com.gessec.backend.modules.alarmaactiva.dto;

/** Totales globales de activaciones (toda la BD): recibidas, en proceso y terminadas. */
public record ActivacionEstadisticasDto(long total, long recibidas, long enProceso, long terminadas) {
}
