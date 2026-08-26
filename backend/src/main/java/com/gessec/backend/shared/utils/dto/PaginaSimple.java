package com.gessec.backend.shared.utils.dto;

import org.springframework.data.domain.Page;

import java.util.List;

/**
 * Envoltura estable de una página (evita serializar {@code PageImpl} directamente,
 * que Spring desaconseja). Campos con los mismos nombres que Spring {@code Page}
 * para reutilizar el parser del frontend.
 */
public record PaginaSimple<C>(
        List<C> content,
        int number,
        int size,
        long totalElements,
        int totalPages
) {
    public static <C> PaginaSimple<C> de(Page<C> page) {
        return new PaginaSimple<>(
                page.getContent(), page.getNumber(), page.getSize(),
                page.getTotalElements(), page.getTotalPages());
    }
}
