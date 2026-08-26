package com.gessec.backend.shared.jdbc;

import java.util.List;

/** Resultado inmutable común de todos los listados JDBC paginados. */
public record ResultadoJdbc<T>(List<T> contenido, long total) {
    public ResultadoJdbc {
        contenido = List.copyOf(contenido);
    }
}
