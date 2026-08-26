package com.gessec.backend.shared.utils.dto;

import java.util.List;
import java.util.Map;

/**
 * Respuesta unificada de un listado paginado que incluye las estadísticas globales
 * en la misma petición (evita una segunda llamada a /estadisticas). La forma de los
 * campos de paginación coincide con la de Spring {@code Page} para reutilizar el
 * parser del frontend; se añade {@code estadisticas} y {@code opcionesFiltro}
 * (listas de valores distintos para poblar los combos de filtro data-driven, ya que
 * con paginación el cliente no ve todos los elementos).
 *
 * @param <C> tipo del contenido (DTO de fila)
 * @param <S> tipo del DTO de estadísticas del módulo
 */
public record PaginaConEstadisticas<C, S>(
        List<C> content,
        int number,
        int size,
        long totalElements,
        int totalPages,
        S estadisticas,
        Map<String, List<String>> opcionesFiltro
) {
    public static <C, S> PaginaConEstadisticas<C, S> de(
            List<C> content, int number, int size, long totalElements, S estadisticas) {
        return de(content, number, size, totalElements, estadisticas, Map.of());
    }

    public static <C, S> PaginaConEstadisticas<C, S> de(
            List<C> content, int number, int size, long totalElements, S estadisticas,
            Map<String, List<String>> opcionesFiltro) {
        int totalPages = size <= 0 ? 0 : (int) Math.ceil((double) totalElements / size);
        return new PaginaConEstadisticas<>(content, number, size, totalElements, totalPages, estadisticas, opcionesFiltro);
    }
}
