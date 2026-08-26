package com.gessec.backend.shared.jdbc;

public final class BusquedaRelevante {
    private BusquedaRelevante() { }

    public static Long parsearId(String texto) {
        try { return texto == null || texto.isBlank() ? null : Long.valueOf(texto.trim()); }
        catch (NumberFormatException ignored) { return null; }
    }

    public static String ordenarPorId(String alias, String desempate, boolean buscar) {
        if (!buscar) return " ORDER BY " + desempate;
        return " ORDER BY CASE WHEN :idBusqueda IS NOT NULL AND " + alias + ".id = :idBusqueda THEN 0"
                + " WHEN CAST(" + alias + ".id AS TEXT) ILIKE :patron THEN 1 ELSE 2 END, " + desempate;
    }
}
