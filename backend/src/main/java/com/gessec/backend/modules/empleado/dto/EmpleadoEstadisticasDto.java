package com.gessec.backend.modules.empleado.dto;

/**
 * Totales globales de la plantilla (respetando los filtros de búsqueda/tipo del
 * listado). Se calculan en una sola consulta con agregación condicional para que
 * las tarjetas de resumen reflejen TODOS los empleados, no solo la página actual.
 * {@code activos} es derivado: total menos ausencias.
 */
public record EmpleadoEstadisticasDto(long total, long ausencias, long conCuenta) {

    public long activos() {
        return total - ausencias;
    }
}
