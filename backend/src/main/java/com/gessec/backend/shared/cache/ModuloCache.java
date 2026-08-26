package com.gessec.backend.shared.cache;

public enum ModuloCache {
    INCIDENCIAS("incidencias"), PATRULLAS("patrullas"), ACTIVACIONES("activaciones"),
    EMPLEADOS("empleados"), ALARMAS("alarmas"), URBANIZACIONES("urbanizaciones"),
    LLAMADAS("llamadas");

    private final String prefix;
    ModuloCache(String prefix) { this.prefix = prefix; }
    public String prefix() { return prefix; }
}
