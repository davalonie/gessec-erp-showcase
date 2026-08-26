package com.gessec.backend.shared.utils.dto;

import java.util.List;
import java.util.Map;

public record ResumenListado<S>(S estadisticas, Map<String, List<String>> opcionesFiltro) {
    public static <S> ResumenListado<S> soloEstadisticas(S estadisticas) {
        return new ResumenListado<>(estadisticas, Map.of());
    }
}
