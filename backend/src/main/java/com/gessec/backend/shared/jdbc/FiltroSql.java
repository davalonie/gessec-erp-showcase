package com.gessec.backend.shared.jdbc;

import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;

/** Builder mínimo: concatena únicamente fragmentos constantes y parametriza valores. */
public final class FiltroSql {
    private final StringBuilder sql = new StringBuilder(" WHERE 1=1");
    private final MapSqlParameterSource parametros = new MapSqlParameterSource();

    public FiltroSql parametro(String nombre, Object valor) {
        parametros.addValue(nombre, valor);
        return this;
    }

    public FiltroSql si(boolean condicion, String fragmento, String nombre, Object valor) {
        if (condicion) {
            sql.append(fragmento);
            parametros.addValue(nombre, valor);
        }
        return this;
    }

    public String sql() { return sql.toString(); }
    public MapSqlParameterSource parametros() { return parametros; }
}
